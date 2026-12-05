using System.Collections;
using CampfireFriends.Locomotion;
using CampfireFriends.Menu;
using CampfireFriends.Network;
using Oculus.Interaction;
using Oculus.Interaction.Locomotion;
using UnityEngine;
using UnityEngine.Playables;

namespace CampfireFriends.Arrival
{
    public enum VanPhase : byte { Waiting, Riding, Parked, DoorOpen }

    /// <summary>Plays the authored ride, then hands control to the door and ferry landing.</summary>
    public sealed class VanArrival : MonoBehaviour
    {
        [SerializeField] private PlayableDirector _timeline;
        [SerializeField] private Transform[] _seats;
        [SerializeField] private Transform _exit;
        [SerializeField] private Transform _door;
        [SerializeField] private PlankButton _stepOut;
        [SerializeField] private Object _locomotor;
        [SerializeField] private SlideMover _walking;
        [SerializeField, Min(0.1f)] private float _doorTravel = 0.85f;

        private NetworkStory _network;
        private GrabInteractable _doorGrab;
        private Vector3 _closed;
        private VanPhase _localPhase;
        private bool _ready;
        private bool _seatTaken;
        private bool _riding;
        private bool _walkingWasEnabled;
        private bool _doorRequested;
        private bool _exiting;
        public bool Finished { get; private set; }
        private VanPhase Phase => _network != null ? _network.ArrivalPhase : _localPhase;
        private float Elapsed => _network != null ? _network.ArrivalElapsed : Time.time - _localStart;
        private float _localStart;

        private void Awake()
        {
            _closed = _door.localPosition;
            _doorGrab = InstallDoorGrab();
            _timeline.playOnAwake = false;
            _stepOut.Clicked.AddListener(StepOut);
            _stepOut.gameObject.SetActive(false);
        }

        public void Prepare(NetworkStory network)
        {
            _network = network;
            _ready = true;
        }

        public void BeginRide()
        {
            if (!_ready || Phase != VanPhase.Waiting) return;
            if (_network != null) _network.BeginArrival((float)_timeline.duration);
            else
            {
                _localStart = Time.time;
                _localPhase = VanPhase.Riding;
            }
        }

        public bool Started => Phase != VanPhase.Waiting;

        private void Update()
        {
            if (!_ready || Finished || Phase == VanPhase.Waiting) return;
            if (!_seatTaken)
            {
                _seatTaken = true;
                int seat = _network != null ? _network.LocalTaskSeat.Slot : 0;
                MoveTo(_seats[Mathf.Clamp(seat, 0, _seats.Length - 1)]);
                if (_walking != null)
                {
                    _walkingWasEnabled = _walking.enabled;
                    _walking.enabled = false;
                }
            }

            if (Phase == VanPhase.Riding)
            {
                if (!_riding)
                {
                    _riding = true;
                    _timeline.extrapolationMode = DirectorWrapMode.Hold;
                    _timeline.time = Mathf.Min(Elapsed, (float)_timeline.duration);
                    _timeline.Play();
                }
                if (_network == null && Elapsed >= _timeline.duration) _localPhase = VanPhase.Parked;
                return;
            }

            if (_riding)
            {
                _timeline.time = _timeline.duration;
                _timeline.Evaluate();
                _timeline.Pause();
                _riding = false;
            }

            bool open = Phase == VanPhase.DoorOpen;
            _doorGrab.enabled = !open;
            if (!open && !_doorRequested && _door.localPosition.z <= _closed.z - _doorTravel * 0.94f)
            {
                _doorRequested = true;
                if (_network != null) _network.RPC_OpenVanDoor();
                else _localPhase = VanPhase.DoorOpen;
            }
            if (open) _door.localPosition = _closed + Vector3.back * _doorTravel;
            _stepOut.gameObject.SetActive(open);
        }

        private void StepOut()
        {
            if (Phase != VanPhase.DoorOpen || Finished || _exiting) return;
            _exiting = true;
            StartCoroutine(StepOutWithFade());
        }

        private IEnumerator StepOutWithFade()
        {
            var fade = OVRScreenFade.instance;
            if (fade != null)
            {
                fade.fadeTime = 0.25f;
                fade.FadeOut();
                yield return new WaitForSeconds(0.25f);
            }
            MoveTo(_exit);
            if (_network != null) _network.RPC_ExitVan();
            if (_walking != null) _walking.enabled = _walkingWasEnabled;
            _stepOut.gameObject.SetActive(false);
            Finished = true;
            if (fade != null) fade.FadeIn();
        }

        private void MoveTo(Transform destination)
        {
            if (_locomotor is ILocomotionEventHandler handler)
                handler.HandleLocomotionEvent(new LocomotionEvent(GetInstanceID(), destination.position,
                    LocomotionEvent.TranslationType.Absolute));
        }

        private GrabInteractable InstallDoorGrab()
        {
            var body = _door.gameObject.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
            var grabbable = _door.gameObject.AddComponent<Grabbable>();
            grabbable.InjectOptionalRigidbody(body);
            grabbable.InjectOptionalThrowWhenUnselected(false);
            var slider = _door.gameObject.AddComponent<OneGrabTranslateTransformer>();
            slider.InjectOptionalConstraints(new OneGrabTranslateTransformer.OneGrabTranslateConstraints
            {
                MinX = Limit(_closed.x), MaxX = Limit(_closed.x),
                MinY = Limit(_closed.y), MaxY = Limit(_closed.y),
                MinZ = Limit(_closed.z - _doorTravel), MaxZ = Limit(_closed.z)
            });
            grabbable.InjectOptionalOneGrabTransformer(slider);
            var grab = _door.gameObject.AddComponent<GrabInteractable>();
            grab.InjectAllGrabInteractable(body);
            grab.InjectOptionalPointableElement(grabbable);
            grab.MaxSelectingInteractors = 1;
            grab.enabled = false;
            return grab;
        }

        private static FloatConstraint Limit(float value) => new FloatConstraint { Constrain = true, Value = value };
    }
}
