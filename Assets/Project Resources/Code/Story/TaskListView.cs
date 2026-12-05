using System.Text;
using TMPro;
using UnityEngine;

namespace CampfireFriends.Story
{
    /// <summary>The checklist beside the pulled-up map: what's left to do in Night 1's current sequence.</summary>
    public class TaskListView : StoryListener
    {
        [SerializeField] private TMP_Text _text;

        private Night01Sequence _drawn = (Night01Sequence)(-1);
        private long _drawnFlags = -1;
        private Night01Flag _drawnEquipment;
        private (int Slot, int Roster) _drawnSeat;

        protected override void OnFlag(Night01Flag flag, bool live) { }

        private void Update()
        {
            if (_text == null) return;
            if (Story == null || !Stories.Running)
            {
                _text.text = "<b>TONIGHT</b>\n\nNo shift running.";
                _drawnFlags = -1;
                return;
            }
            var seat = Stories.LocalTaskContext(Story);
            if (Story.Sequence == _drawn && Story.State.Flags == _drawnFlags
                && Story.State.LocalEquipment == _drawnEquipment && seat == _drawnSeat) return;
            _drawn = Story.Sequence;
            _drawnFlags = Story.State.Flags;
            _drawnEquipment = Story.State.LocalEquipment;
            _drawnSeat = seat;

            var tasks = Night01Tasks.ForGuard(Story.State, _drawn, seat.Slot, seat.Roster);
            if (tasks.Count == 0)
            {
                _text.text = "<b>TONIGHT</b>\n\nNo assignment for you right now.";
                return;
            }

            var sb = new StringBuilder($"<b>TONIGHT</b>\n<size=75%>{Night01Tasks.GuardTitle(_drawn)}</size>\n\n");
            foreach (var task in tasks)
                sb.Append(task.Done ? $"<color=#8a8a7a><s>[x] {task.Text}</s></color>\n" : $"[  ] {task.Text}\n");
            _text.text = sb.ToString();
        }
    }
}
