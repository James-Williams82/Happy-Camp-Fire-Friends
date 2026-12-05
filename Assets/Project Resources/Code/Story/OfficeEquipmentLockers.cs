using CampfireFriends.Network;
using Fusion;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using TMPro;
using UnityEngine;

namespace CampfireFriends.Story
{
    /// <summary>Stocks the four office lockers from the host's stable guard assignments.</summary>
    public sealed class OfficeEquipmentLockers : MonoBehaviour
    {
        [SerializeField] private GameObject[] _lockers;
        [SerializeField] private GameObject[] _legacyPickups;
        [SerializeField] private GameObject _walkieModel;
        [SerializeField] private GameObject _flashlightModel;
        [SerializeField] private FlashlightEquip _flashlightEquip;
        [SerializeField] private Vector3 _labelOffset = new Vector3(0f, 1.80f, 0.28f);
        [SerializeField] private Vector3 _walkieOffset = new Vector3(-0.18f, 1.16f, 0.28f);
        [SerializeField] private Vector3 _flashlightOffset = new Vector3(0.18f, 1.16f, 0.28f);

        private const byte Walkie = 1;
        private const byte Flashlight = 2;

        private sealed class Locker
        {
            public TMP_Text Label;
            public GameObject Walkie;
            public GameObject Flashlight;
            public RayInteractable WalkieRay;
            public RayInteractable FlashlightRay;
        }

        private Locker[] _kits;

        private void Awake()
        {
            if (_lockers == null || _lockers.Length != NetworkStory.LockerCount
                || _walkieModel == null || _flashlightModel == null || _flashlightEquip == null)
            {
                Debug.LogError("The office lockers need four placements, equipment models and the local flashlight.", this);
                enabled = false;
                return;
            }

            foreach (var old in _legacyPickups)
                if (old != null) old.SetActive(false);

            _kits = new Locker[_lockers.Length];
            for (int i = 0; i < _lockers.Length; i++)
            {
                int slot = i;
                var parent = _lockers[i].transform;
                var label = new GameObject("Guard Locker Label").AddComponent<TextMeshPro>();
                label.transform.SetParent(parent, false);
                label.transform.localPosition = _labelOffset;
                label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                label.alignment = TextAlignmentOptions.Center;
                label.rectTransform.sizeDelta = new Vector2(0.85f, 0.23f);
                label.fontSize = 0.28f;
                label.color = new Color(0.96f, 0.9f, 0.75f);

                var walkie = Pickup(parent, _walkieModel, "Walkie Pickup", _walkieOffset, slot, Walkie,
                    Night01Flag.RadioCheckIn);
                var flashlight = Pickup(parent, _flashlightModel, "Flashlight Pickup", _flashlightOffset, slot, Flashlight,
                    Night01Flag.FlashlightCollected);
                flashlight.Pickup.UsedLocally.AddListener(_flashlightEquip.Equip);
                _kits[i] = new Locker
                {
                    Label = label,
                    Walkie = walkie.Pickup.gameObject,
                    Flashlight = flashlight.Pickup.gameObject,
                    WalkieRay = walkie.Ray,
                    FlashlightRay = flashlight.Ray
                };
            }
            Refresh();
        }

        private (StoryInteractable Pickup, RayInteractable Ray) Pickup(Transform parent, GameObject model,
            string label, Vector3 position, int slot, byte item, Night01Flag flag)
        {
            var root = new GameObject(label);
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            var visual = Instantiate(model, root.transform, false);
            visual.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) collider.enabled = false;

            var trigger = root.AddComponent<BoxCollider>();
            trigger.size = new Vector3(0.25f, 0.29f, 0.17f);
            var surface = root.AddComponent<ColliderSurface>();
            surface.InjectCollider(trigger);
            var ray = root.AddComponent<RayInteractable>();
            ray.InjectAllRayInteractable(surface);
            var pickup = root.AddComponent<StoryInteractable>();
            pickup.ConfigureLockerEquipment(ray, flag, () => Owns(slot));
            pickup.UsedLocally.AddListener(() =>
            {
                if (Stories.Current is NetworkStory network) network.RPC_CollectLockerItem(slot, item);
            });
            return (pickup, ray);
        }

        private void Update() => Refresh();

        internal bool TryGetLocalLockerPosition(Night01Flag item, out Vector3 position)
        {
            if (_kits != null)
            {
                for (int i = 0; i < _kits.Length; i++)
                {
                    if (!Owns(i)) continue;
                    position = (item == Night01Flag.RadioCheckIn ? _kits[i].Walkie : _kits[i].Flashlight).transform.position;
                    return true;
                }
            }
            position = default;
            return false;
        }

        private void Refresh()
        {
            var story = Stories.Current;
            var network = story as NetworkStory;
            bool running = Stories.Running && story != null;
            for (int i = 0; i < _kits.Length; i++)
            {
                var assignment = network != null ? network.LockerAt(i) : default;
                bool stocked = running && (network != null ? assignment.Guard != PlayerRef.None : i == 0);
                bool mine = stocked && Owns(i);
                byte collected = assignment.Collected;
                if (mine)
                {
                    if ((story.State.LocalEquipment & Night01Flag.RadioCheckIn) != 0) collected |= Walkie;
                    if ((story.State.LocalEquipment & Night01Flag.FlashlightCollected) != 0) collected |= Flashlight;
                }

                var kit = _kits[i];
                string status = mine ? "YOUR LOCKER" : stocked ? "ASSIGNED" : "UNASSIGNED";
                string text = $"<b>GUARD {i + 1:00}</b>\n<size=65%>{status}</size>";
                if (kit.Label.text != text) kit.Label.text = text;
                kit.WalkieRay.enabled = mine;
                kit.FlashlightRay.enabled = mine;
                kit.Walkie.SetActive(stocked && (collected & Walkie) == 0);
                kit.Flashlight.SetActive(stocked && (collected & Flashlight) == 0);
            }
        }

        private static bool Owns(int index)
        {
            if (!Stories.Running) return false;
            var story = Stories.Current;
            if (story is not NetworkStory network) return story != null && index == 0;
            var player = network.Runner.LocalPlayer;
            return player != PlayerRef.None && network.LockerAt(index).Guard == player;
        }
    }
}
