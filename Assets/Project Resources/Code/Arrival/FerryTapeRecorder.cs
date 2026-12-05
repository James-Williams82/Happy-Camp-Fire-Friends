using CampfireFriends.Menu;
using UnityEngine;
using UnityEngine.Playables;

namespace CampfireFriends.Arrival
{
    public sealed class FerryTapeRecorder : MonoBehaviour
    {
        [SerializeField] private Ferry _ferry;
        [SerializeField] private PlankButton _play;
        [SerializeField] private bool _usePlayButtonTemplate;
        [SerializeField] private PlayableDirector _monologue;
        private bool _started;

        private void Awake()
        {
            if (_usePlayButtonTemplate)
            {
                _play = Instantiate(_play, transform, false);
                _play.name = "Cassette Play Button";
                _play.Clicked = new UnityEngine.Events.UnityEvent();
                _play.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.93f, -0.11f), Quaternion.identity);
                _play.transform.localScale = Vector3.one * 0.62f;
                _play.gameObject.SetActive(true);
            }
            _monologue.playOnAwake = false;
            _play.Clicked.AddListener(_ferry.PlayTape);
        }

        private void Update()
        {
            var state = _ferry.Ride.State;
            bool armed = _ferry.TapeArmed;
            bool canPlay = !armed && state != FerryState.Arrived;
            if (_play.Interactable != canPlay) _play.Interactable = canPlay;
            string label = state == FerryState.Arrived && _monologue.state != PlayState.Playing
                ? "TAPE STOPPED" : _started ? "TAPE PLAYING" : armed ? "TAPE READY" : "PLAY TAPE";
            if (_play.Text != label) _play.Text = label;

            if (!armed || state != FerryState.Crossing) return;
            double elapsed = _ferry.Ride.UnderWay;
            if (!_started)
            {
                _started = true;
                _monologue.time = elapsed;
                _monologue.Play();
            }
            else if (_monologue.state == PlayState.Playing && System.Math.Abs(_monologue.time - elapsed) > 0.3)
            {
                _monologue.time = elapsed;
            }
        }
    }
}
