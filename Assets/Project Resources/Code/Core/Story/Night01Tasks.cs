using System.Collections.Generic;

namespace CampfireFriends.Story
{
    /// <summary>One step of tonight's work, as the guard's checklist shows it.</summary>
    public readonly struct Night01Task
    {
        public readonly string Text;
        public readonly bool Done;
        public readonly Night01Flag CompletionFlag;

        public Night01Task(string text, bool done, Night01Flag completionFlag)
        {
            Text = text;
            Done = done;
            CompletionFlag = completionFlag;
        }
    }

    /// <summary>
    /// The steps of Night 1's current sequence, ticked off from the story's flags: what the map's
    /// checklist shows. Optional extras (the notice, the wrong breaker, the basketball) are left off.
    /// </summary>
    public static class Night01Tasks
    {
        private static readonly Dictionary<Night01Sequence, (string text, Night01Flag done)[]> Steps =
            new Dictionary<Night01Sequence, (string, Night01Flag)[]>
            {
                [Night01Sequence.Arrival] = new[]
                {
                    ("Step off the ferry onto the dock", Night01Flag.DockReached),
                    ("Grab the chain to open the dock gate", Night01Flag.GateOpened),
                    ("Find the security office (behind Cabin 6)", Night01Flag.OfficeVisited),
                },
                [Night01Sequence.Office] = new[]
                {
                    ("Take a walkie from your locker", Night01Flag.RadioCheckIn),
                    ("Take a flashlight from your locker", Night01Flag.FlashlightCollected),
                    ("Read the work orders on the desk", Night01Flag.WorkOrderViewed),
                    ("Take a map from the north wall", Night01Flag.MapInspected),
                },
                [Night01Sequence.Generator] = new[]
                {
                    ("Take the fuse from the shed cabinet", Night01Flag.FuseCollected),
                    ("Take the fuel can", Night01Flag.FuelCollected),
                    ("Insert the fuse in the breaker panel", Night01Flag.FuseInserted),
                    ("Pour the fuel into the generator", Night01Flag.GeneratorFueled),
                    ("Pull the generator's starter", Night01Flag.GeneratorStarted),
                    ("Switch on SECURITY at the breaker panel", Night01Flag.SecurityCircuitOn),
                },
                [Night01Sequence.Cabin6] = new[]
                {
                    ("Go to Cabin 6", Night01Flag.Cabin06Arrived),
                    ("Board up Cabin 6's doorway", Night01Flag.Cabin06Secured),
                },
                [Night01Sequence.Perimeter] = new[]
                {
                    ("Check the dining-hall latch", Night01Flag.DiningHallInspected),
                    ("Check the service-gate padlock by the court", Night01Flag.PerimeterInspected),
                },
                [Night01Sequence.Finale] = new[]
                {
                    ("Head back to the security office", Night01Flag.BackAtOffice),
                },
                [Night01Sequence.ShiftLog] = new[]
                {
                    ("Head back to the security office", Night01Flag.BackAtOffice),
                    ("File the shift log at the desk", Night01Flag.Completed),
                },
            };

        public static IReadOnlyList<Night01Task> For(StoryState state, Night01Sequence sequence)
        {
            var tasks = new List<Night01Task>();
            if (state == null || !Steps.TryGetValue(sequence, out var steps)) return tasks;
            foreach (var (text, done) in steps) tasks.Add(new Night01Task(text, state.Has(done), done));
            return tasks;
        }

        // Three bits per slot: zero is vacant, one through four are characters, and five is a
        // connected guard whose character input has not reached the session yet.
        public static int AddCrewMember(int roster, int slot, GuardCharacter? character) =>
            roster | ((character.HasValue ? (int)character.Value + 1 : 5) << (slot * 3));

        private static int MemberAt(int roster, int slot) => (roster >> (slot * 3)) & 7;

        /// <summary>Work prefers the relevant character. Spare groups go to the least-loaded active guard.</summary>
        public static IReadOnlyList<Night01Task> ForGuard(StoryState state, Night01Sequence sequence, int slot, int roster)
        {
            if (state == null)
                return System.Array.Empty<Night01Task>();

            var tasks = new List<Night01Task>();
            if (sequence >= Night01Sequence.Generator && sequence <= Night01Sequence.Perimeter)
            {
                var owners = AssignmentOwners(roster);
                AppendGuardSteps(tasks, state, Night01Sequence.Generator, slot, owners[0]);
                AppendGuardSteps(tasks, state, Night01Sequence.Perimeter, slot, owners[1], Night01Flag.DiningHallInspected);
                AppendGuardSteps(tasks, state, Night01Sequence.Cabin6, slot, owners[2]);
                AppendGuardSteps(tasks, state, Night01Sequence.Perimeter, slot, owners[3], Night01Flag.PerimeterInspected);
            }
            else
            {
                int reportOwner = sequence == Night01Sequence.ShiftLog ? LeastLoaded(roster, new int[4]) : -1;
                AppendGuardSteps(tasks, state, sequence, slot, reportOwner);
            }
            return tasks;
        }

        private static int[] AssignmentOwners(int roster)
        {
            var affinities = new[] { GuardCharacter.Daniel, GuardCharacter.Sarah, GuardCharacter.Robert, GuardCharacter.Michael };
            var owners = new[] { -1, -1, -1, -1 };
            var loads = new int[4];
            for (int group = 0; group < affinities.Length; group++)
            {
                for (int seat = 0; seat < loads.Length; seat++)
                {
                    if (MemberAt(roster, seat) != (int)affinities[group] + 1) continue;
                    owners[group] = seat;
                    loads[seat]++;
                    break;
                }
            }
            for (int group = 0; group < owners.Length; group++)
            {
                if (owners[group] >= 0) continue;
                int seat = LeastLoaded(roster, loads);
                if (seat < 0) break;
                owners[group] = seat;
                loads[seat]++;
            }
            return owners;
        }

        private static int LeastLoaded(int roster, int[] loads)
        {
            int best = -1;
            for (int seat = 0; seat < loads.Length; seat++)
            {
                if (MemberAt(roster, seat) == 0 || (best >= 0 && loads[seat] >= loads[best])) continue;
                best = seat;
            }
            return best;
        }

        private static void AppendGuardSteps(List<Night01Task> tasks, StoryState state, Night01Sequence sequence,
            int slot, int owner, Night01Flag only = Night01Flag.None)
        {
            if (!Steps.TryGetValue(sequence, out var steps)) return;
            foreach (var (text, done) in steps)
            {
                if (only != Night01Flag.None && done != only) continue;
                if (sequence == Night01Sequence.ShiftLog && done == Night01Flag.BackAtOffice)
                {
                    tasks.Add(new Night01Task(text, state.Has(done), done));
                    continue;
                }
                bool assigned = sequence >= Night01Sequence.Generator && sequence <= Night01Sequence.Perimeter;
                if ((assigned || owner >= 0) && (slot < 0 || slot != owner)) continue;

                bool complete = done == Night01Flag.RadioCheckIn || done == Night01Flag.FlashlightCollected
                    || done == Night01Flag.MapInspected
                    ? (state.LocalEquipment & done) != 0 : state.Has(done);
                tasks.Add(new Night01Task(text, complete, done));
            }
        }

        public static string GuardTitle(Night01Sequence sequence) =>
            sequence >= Night01Sequence.Generator && sequence <= Night01Sequence.Perimeter
                ? "Afternoon assignments" : Title(sequence);

        /// <summary>The sequence's heading on the checklist.</summary>
        public static string Title(Night01Sequence sequence)
        {
            switch (sequence)
            {
                case Night01Sequence.Arrival: return "Arrival";
                case Night01Sequence.Office: return "Security office";
                case Night01Sequence.Generator: return "Power (maintenance shed)";
                case Night01Sequence.Cabin6: return "Cabin 6";
                case Night01Sequence.Perimeter: return "Perimeter walk";
                case Night01Sequence.Finale: return "Back to the office";
                case Night01Sequence.ShiftLog: return "Shift log";
                default: return "Shift complete";
            }
        }
    }
}
