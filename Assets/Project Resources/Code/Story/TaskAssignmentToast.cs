using TMPro;
using UnityEngine;

namespace CampfireFriends.Story
{
    /// <summary>Announces a new checklist section while the field map is closed or open.</summary>
    public sealed class TaskAssignmentToast : StoryListener
    {
        [SerializeField, Min(1f)] private float _seconds = 3.5f;
        [SerializeField, Min(0.1f)] private float _fadeSeconds = 0.45f;
        private Transform _head;
        private TextMeshPro _text;
        private Night01Sequence _seen;
        private (int Slot, int Roster) _seenSeat;
        private float _started;

        public void Initialize(Transform head)
        {
            _head = head;
            var caption = new GameObject("Task Assignment Toast");
            caption.transform.SetParent(transform, false);
            _text = caption.AddComponent<TextMeshPro>();
            _text.rectTransform.sizeDelta = new Vector2(0.9f, 0.18f);
            _text.fontSize = 0.21f;
            _text.alignment = TextAlignmentOptions.Center;
            _text.color = new Color(1f, 0.93f, 0.75f);
            _text.gameObject.SetActive(false);
        }

        protected override void OnBound()
        {
            _seen = Story.Sequence;
            _seenSeat = Stories.LocalTaskContext(Story);
            if (_text != null) _text.gameObject.SetActive(false);
        }

        protected override void OnFlag(Night01Flag flag, bool live) { }

        private void LateUpdate()
        {
            if (_text == null) return;
            if (_head == null || Story == null || !Stories.Running)
            {
                _text.gameObject.SetActive(false);
                return;
            }

            var sequence = Story.Sequence;
            var seat = Stories.LocalTaskContext(Story);
            string assignment = Night01Tasks.GuardTitle(sequence);
            bool changed = assignment != Night01Tasks.GuardTitle(_seen) || seat != _seenSeat;
            _seen = sequence;
            if (changed)
            {
                _seenSeat = seat;
                _started = Time.unscaledTime;
                _text.text = $"<size=75%>NEW TASK ASSIGNED</size>\n{assignment}";
                bool hasWork = false;
                foreach (var task in Night01Tasks.ForGuard(Story.State, sequence, seat.Slot, seat.Roster))
                    hasWork |= !task.Done;
                _text.gameObject.SetActive(hasWork);
            }

            if (!_text.gameObject.activeSelf) return;
            float elapsed = Time.unscaledTime - _started;
            if (elapsed >= _seconds)
            {
                _text.gameObject.SetActive(false);
                return;
            }

            _text.alpha = Mathf.Clamp01(Mathf.Min(elapsed, _seconds - elapsed) / _fadeSeconds);
            var position = _head.position + _head.forward * 1.35f + _head.up * 0.27f;
            _text.transform.SetPositionAndRotation(position, _head.rotation);
        }
    }
}
