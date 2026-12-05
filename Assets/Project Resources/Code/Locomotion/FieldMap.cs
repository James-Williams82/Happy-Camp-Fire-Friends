using System.Collections.Generic;
using CampfireFriends.Story;
using TMPro;
using UnityEngine;

namespace CampfireFriends.Locomotion
{
    /// <summary>
    /// The camp map, pulled up with a click of the left stick: it opens in front of the guard at
    /// chest height with a dot where they're standing, and comes along as they walk and turn,
    /// gliding after the head rather than locked to it. Click again to put it away.
    /// The image maps to the camp at <see cref="_metresPerPixel"/> around <see cref="_originPixel"/>
    /// (the main gate), as the camp was blocked out from it.
    /// </summary>
    public class FieldMap : MonoBehaviour
    {
        [SerializeField] private Transform _head;
        [Tooltip("What opens and closes: the map image and the checklist beside it.")]
        [SerializeField] private Transform _board;
        [Tooltip("The dot, a child of the map image (whose local x/y span the image from -0.5 to 0.5).")]
        [SerializeField] private Transform _youAreHere;

        [SerializeField] private OVRInput.Button _toggle = OVRInput.Button.PrimaryThumbstick;
        [SerializeField] private OVRInput.Controller _controller = OVRInput.Controller.LTouch;

        [Header("The map image")]
        [SerializeField] private Vector2 _imagePixels = new Vector2(1536f, 1024f);
        [SerializeField] private Vector2 _originPixel = new Vector2(565f, 880f);
        [SerializeField] private float _metresPerPixel = 0.12f;

        [Header("Placement")]
        [SerializeField] private float _ahead = 0.5f;
        [SerializeField] private float _below = 0.22f;
        [Tooltip("How quickly the map catches up with the head; higher is snappier.")]
        [SerializeField, Min(0.5f)] private float _follow = 4f;

        private readonly Dictionary<Night01Flag, Transform> _taskLocations = new Dictionary<Night01Flag, Transform>();
        private Transform _nextTask;
        private OfficeEquipmentLockers _lockers;
        private Cabin6Watcher _cabin;
        private IStoryAuthority _markedStory;
        private Night01Sequence _markedSequence;
        private long _markedFlags;
        private Night01Flag _markedEquipment;
        private (int Slot, int Roster) _markedSeat;
        private Night01Flag _nextFlag;
        private TMP_Text _worldMarker;
        private int _distanceShown = -1;

        public bool Open => _board != null && _board.gameObject.activeSelf;

        private void Start()
        {
            if (_board != null) _board.gameObject.SetActive(false);
            if (_youAreHere != null) CreateTaskMarker();
            if (_head != null && _board != null)
            {
                var toast = GetComponent<Story.TaskAssignmentToast>();
                if (toast == null) toast = gameObject.AddComponent<Story.TaskAssignmentToast>();
                toast.Initialize(_head);
                CreateWorldMarker();
            }
        }

        private void Update()
        {
            if (_head == null || _board == null) return;
            if (!Stories.CanUseFieldTools && Open) Show(false);
            if (Stories.CanUseFieldTools && OVRInput.GetDown(_toggle, _controller)) Show(!Open);
            UpdateWorldMarker();
            if (!Open) return;

            var goal = Held();
            float t = 1f - Mathf.Exp(-_follow * Time.deltaTime);
            _board.SetPositionAndRotation(Vector3.Lerp(_board.position, goal.position, t), Quaternion.Slerp(_board.rotation, goal.rotation, t));
            Mark();
        }

        private void CreateWorldMarker()
        {
            _worldMarker = new GameObject("Task Distance Marker").AddComponent<TextMeshPro>();
            _worldMarker.transform.SetParent(transform, false);
            _worldMarker.alignment = TextAlignmentOptions.Center;
            _worldMarker.fontSize = 0.16f;
            _worldMarker.rectTransform.sizeDelta = new Vector2(0.45f, 0.2f);
            _worldMarker.color = new Color(1f, 0.8f, 0.24f);
            _worldMarker.gameObject.SetActive(false);
        }

        private void UpdateWorldMarker()
        {
            if (_worldMarker == null) return;
            var destination = default(Vector3);
            bool visible = !Open && TryGetNextDestination(out destination);
            var toTarget = destination - _head.position;
            Vector3 offset = toTarget + Vector3.up * 0.45f;
            visible &= Vector3.Dot(_head.forward, offset) > 0.15f;
            _worldMarker.gameObject.SetActive(visible);
            if (!visible) return;

            const float maximumDepth = 3f;
            Vector3 position = _head.position + Vector3.ClampMagnitude(offset, maximumDepth);
            float distance = Flat(toTarget).magnitude;
            int metres = Mathf.RoundToInt(distance);
            if (metres != _distanceShown)
            {
                _distanceShown = metres;
                _worldMarker.text = $"<size=70%>●</size>\n{metres} m";
            }
            _worldMarker.transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(position - _head.position, Vector3.up));
            _worldMarker.transform.localScale = Vector3.one * Mathf.Clamp(offset.magnitude / maximumDepth, 0.2f, 1f);
        }

        private void Show(bool open)
        {
            _board.gameObject.SetActive(open);
            if (!open) return;

            var held = Held();
            _board.SetPositionAndRotation(held.position, held.rotation);
            Mark();
        }

        /// <summary>Where the map is held: ahead of the head at chest height, facing the eyes, tipped back.</summary>
        private Pose Held()
        {
            var forward = Flat(_head.forward);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            var position = _head.position + forward.normalized * _ahead - Vector3.up * _below;
            return new Pose(position, Quaternion.LookRotation(position - _head.position, Vector3.up));
        }

        private void Mark()
        {
            if (_youAreHere == null) return;
            PlacePin(_youAreHere, _head.position);
            if (TryGetNextDestination(out var destination)) PlacePin(_nextTask, destination);
            else _nextTask.gameObject.SetActive(false);
        }

        private void PlacePin(Transform pin, Vector3 world)
        {
            var pixel = new Vector2(_originPixel.x + world.x / _metresPerPixel, _originPixel.y - world.z / _metresPerPixel);
            var uv = new Vector2(pixel.x / _imagePixels.x, 1f - pixel.y / _imagePixels.y);
            bool onMap = uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
            pin.gameObject.SetActive(onMap);
            if (onMap) pin.localPosition = new Vector3(uv.x - 0.5f, uv.y - 0.5f, pin.localPosition.z);
        }

        private void CreateTaskMarker()
        {
            _nextTask = Instantiate(_youAreHere, _youAreHere.parent);
            _nextTask.name = "Next Assigned Task";
            _nextTask.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var dot = _youAreHere.localScale;
            _nextTask.localScale = new Vector3(dot.x * 1.55f, dot.x * 1.55f, 0.001f);
            _nextTask.localPosition = new Vector3(0f, 0f, -0.002f);
            if (_nextTask.TryGetComponent<Renderer>(out var renderer))
            {
                var paint = new MaterialPropertyBlock();
                paint.SetColor("_BaseColor", new Color(1f, 0.76f, 0.08f));
                renderer.SetPropertyBlock(paint);
            }
            _nextTask.gameObject.SetActive(false);

            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var zone in root.GetComponentsInChildren<StoryZone>(true))
                    if (zone.RaisesFlag != Night01Flag.None) _taskLocations[zone.RaisesFlag] = zone.transform;
                foreach (var interaction in root.GetComponentsInChildren<StoryInteractable>(true))
                    if (interaction.RaisesFlag != Night01Flag.None) _taskLocations[interaction.RaisesFlag] = interaction.transform;
                foreach (var log in root.GetComponentsInChildren<ShiftLog>(true))
                    _taskLocations[Night01Flag.Completed] = log.transform;
                if (_lockers == null) _lockers = root.GetComponentInChildren<OfficeEquipmentLockers>(true);
                if (_cabin == null) _cabin = root.GetComponentInChildren<Cabin6Watcher>(true);
            }
        }

        private bool TryGetNextDestination(out Vector3 destination)
        {
            destination = default;
            var story = Stories.Current;
            if (!Stories.Running || story == null) return false;

            if (story.Sequence >= Night01Sequence.Generator && story.Sequence < Night01Sequence.Complete
                && !Stories.CanUseFieldTools && _taskLocations.TryGetValue(Night01Flag.MapInspected, out var map))
            {
                destination = map.position;
                return true;
            }

            var seat = Stories.LocalTaskContext(story);
            if (!ReferenceEquals(story, _markedStory) || story.Sequence != _markedSequence || story.State.Flags != _markedFlags
                || story.State.LocalEquipment != _markedEquipment || seat != _markedSeat)
            {
                _markedStory = story;
                _markedSequence = story.Sequence;
                _markedFlags = story.State.Flags;
                _markedEquipment = story.State.LocalEquipment;
                _markedSeat = seat;
                _nextFlag = Night01Flag.None;
                foreach (var task in Night01Tasks.ForGuard(story.State, story.Sequence, seat.Slot, seat.Roster))
                {
                    if (task.Done) continue;
                    _nextFlag = task.CompletionFlag;
                    break;
                }
            }

            if (_lockers != null && (_nextFlag == Night01Flag.RadioCheckIn || _nextFlag == Night01Flag.FlashlightCollected))
            {
                if (_lockers.TryGetLocalLockerPosition(_nextFlag, out destination)) return true;
                if (!_taskLocations.TryGetValue(Night01Flag.OfficeVisited, out var office)) return false;
                destination = office.position;
                return true;
            }
            if (_nextFlag == Night01Flag.Cabin06Secured && _cabin != null)
            {
                destination = _cabin.DoorwayPosition;
                return true;
            }
            if (!_taskLocations.TryGetValue(_nextFlag, out var target) || target == null) return false;
            destination = target.position;
            return true;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
