using System;
using System.Collections.Generic;
using CampfireFriends.Arrival;
using CampfireFriends.Story;
using Fusion;
using UnityEngine;

namespace CampfireFriends.Network
{
    /// <summary>
    /// Night 1 in a session. The host runs the director (starting from the offline story's flags)
    /// and shares the flags, the sequence and every line spoken; guests mirror them and send what
    /// they find to the host. A late joiner gets the whole state and the radio log, without the
    /// sounds of things that already happened.
    /// </summary>
    public class NetworkStory : NetworkBehaviour, IStoryAuthority
    {
        public const int LockerCount = 4;

        public struct LockerAssignment : INetworkStruct
        {
            public PlayerRef Guard;
            public byte Collected;
        }

        [Networked, Capacity(LockerCount)] private NetworkArray<LockerAssignment> GuardLockers => default;

        public LockerAssignment LockerAt(int index) => GuardLockers[index];

        internal (int Slot, int Roster) LocalTaskContext
        {
            get
            {
                int localSlot = -1;
                int roster = 0;
                for (int slot = 0; slot < LockerCount; slot++)
                {
                    var guard = GuardLockers[slot].Guard;
                    if (guard == PlayerRef.None) continue;
                    if (guard == Runner.LocalPlayer) localSlot = slot;
                    GuardCharacter? character = null;
                    if (Runner.TryGetPlayerObject(guard, out var obj) && obj != null
                        && obj.TryGetComponent<PlayerAvatar>(out var avatar) && avatar.CharacterReady)
                        character = avatar.Character;
                    roster = Night01Tasks.AddCrewMember(roster, slot, character);
                }
                return (localSlot, roster);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_CollectLockerItem(int index, byte item, RpcInfo info = default)
        {
            if (!Stories.Running || index < 0 || index >= LockerCount || (item != 1 && item != 2)) return;
            var owner = info.IsInvokeLocal ? Runner.LocalPlayer : info.Source;
            var assignment = GuardLockers[index];
            if (owner == PlayerRef.None || assignment.Guard != owner) return;
            assignment.Collected |= item;
            GuardLockers.Set(index, assignment);
        }

        private void RefreshLockerAssignments()
        {
            for (int i = 0; i < LockerCount; i++)
            {
                var guard = GuardLockers[i].Guard;
                if (guard == PlayerRef.None) continue;
                bool active = false;
                foreach (var player in Runner.ActivePlayers) active |= player == guard;
                if (!active) GuardLockers.Set(i, default);
            }

            foreach (var player in Runner.ActivePlayers)
            {
                int free = -1;
                bool assigned = false;
                for (int i = 0; i < LockerCount; i++)
                {
                    var guard = GuardLockers[i].Guard;
                    assigned |= guard == player;
                    if (free < 0 && guard == PlayerRef.None) free = i;
                }
                if (!assigned && free >= 0)
                    GuardLockers.Set(free, new LockerAssignment { Guard = player });
            }
        }
        [Tooltip("Bixby's recordings; their lengths pace the radio. Optional.")]
        [SerializeField] private RadioVoice _voice;

        [Networked] private long Flags { get; set; }
        [Networked] private byte SharedSequence { get; set; }
        [Networked] private int LineCount { get; set; }
        [Networked] public VanPhase ArrivalPhase { get; private set; }
        [Networked] private float ArrivalStart { get; set; }
        [Networked] private float ArrivalDuration { get; set; }
        [Networked, Capacity(4)] private NetworkArray<PlayerRef> VanPassengersOut => default;

        public float ArrivalElapsed => Mathf.Max(0f, Runner.SimulationTime - ArrivalStart);

        public void BeginArrival(float duration)
        {
            if (!HasStateAuthority || ArrivalPhase != VanPhase.Waiting) return;
            ArrivalStart = Runner.SimulationTime;
            ArrivalDuration = duration;
            ArrivalPhase = VanPhase.Riding;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_OpenVanDoor()
        {
            if (ArrivalPhase == VanPhase.Parked) ArrivalPhase = VanPhase.DoorOpen;
        }

        public bool CrewOutOfVan
        {
            get
            {
                if (ArrivalPhase == VanPhase.Waiting) return true;
                foreach (var player in Runner.ActivePlayers)
                    if (!HasExitedVan(player)) return false;
                return true;
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ExitVan(RpcInfo info = default)
        {
            var player = info.IsInvokeLocal ? Runner.LocalPlayer : info.Source;
            if (ArrivalPhase != VanPhase.DoorOpen || HasExitedVan(player)) return;
            for (int i = 0; i < VanPassengersOut.Length; i++)
            {
                bool active = false;
                foreach (var member in Runner.ActivePlayers)
                    active |= member == VanPassengersOut[i];
                if (active) continue;
                VanPassengersOut.Set(i, player);
                return;
            }
        }

        private bool HasExitedVan(PlayerRef player)
        {
            for (int i = 0; i < VanPassengersOut.Length; i++)
                if (VanPassengersOut[i] == player) return true;
            return false;
        }
        [Networked, Capacity(48)] private NetworkArray<byte> Lines => default;

        private readonly List<int> _log = new List<int>();
        private Night01Director _director;

        public StoryState State { get; } = new StoryState();
        public Night01Sequence Sequence => _director != null ? _director.Sequence : (Night01Sequence)SharedSequence;
        public IReadOnlyList<int> Log => _log;

        internal (int Slot, int Count) LocalTaskSeat
        {
            get
            {
                int slot = 0;
                int count = 0;
                var local = Runner.LocalPlayer;
                foreach (var player in Runner.ActivePlayers)
                {
                    if (player.PlayerId < local.PlayerId) slot++;
                    count++;
                }
                return (slot, count);
            }
        }

        public event Action<int, bool> LineSpoken;

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                var offline = Stories.Current;
                if (offline != null) State.Sync(offline.State.Flags, live: false);

                _director = new Night01Director(State, _voice != null ? _voice.Seconds : (Func<int, float>)null);
                _director.Said += OnSaid;
                _director.Requested += Stories.Apply;
                _director.SequenceChanged += s => SharedSequence = (byte)s;
                State.Raised += (flag, live) => Flags = State.Flags;
                Flags = State.Flags;
            }
            else
            {
                CatchUp(live: false);
            }

            Stories.Register(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState) => Stories.Unregister(this);

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            RefreshLockerAssignments();
            if (ArrivalPhase == VanPhase.Riding && ArrivalElapsed >= ArrivalDuration)
                ArrivalPhase = VanPhase.Parked;
            _director.Tick(Runner.DeltaTime);
            Stories.HoldDaylight(_director.Sequence);
        }

        public override void Render()
        {
            if (!HasStateAuthority) CatchUp(live: true);
        }

        public void Raise(Night01Flag flag)
        {
            if (!Stories.Running) return;
            if (HasStateAuthority) State.Raise(flag);
            else if (!State.Has(flag)) RPC_Raise((long)flag);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Raise(long flag) => State.Raise((Night01Flag)flag);

        private void OnSaid(int line)
        {
            _log.Add(line);
            if (LineCount < Lines.Length) Lines.Set(LineCount, (byte)line);
            LineCount++;
            LineSpoken?.Invoke(line, true);
        }

        private void CatchUp(bool live)
        {
            State.Sync(Flags, live);
            int count = Mathf.Min(LineCount, Lines.Length);
            while (_log.Count < count)
            {
                int line = Lines[_log.Count];
                _log.Add(line);
                LineSpoken?.Invoke(line, live);
            }
        }
    }
}
