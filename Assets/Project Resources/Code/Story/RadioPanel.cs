using System.Collections.Generic;
using CampfireFriends.Menu;
using TMPro;
using UnityEngine;

namespace CampfireFriends.Story
{
    /// <summary>
    /// The guard's handheld walkie: the owner's lines appear as text with a squelch, one at a
    /// time, each up long enough to read. LOG pages back through everything said tonight, so a
    /// line missed while busy is never lost. Reports appear as planks when there's something to
    /// report (the knocking). Each guard must pick up their walkie in the office.
    /// </summary>
    public class RadioPanel : StoryListener, IGuardEquipment
    {
        private enum Channel { Crew, Marty }

        [SerializeField] private TMP_Text _text;
        [SerializeField] private PlankButton _log;
        [SerializeField] private PlankButton _report;
        [SerializeField] private AudioSource _speaker;
        [SerializeField] private GameObject _screen;

        [Tooltip("Bixby's recordings. Lines without one are text only.")]
        [SerializeField] private RadioVoice _voice;
        [SerializeField] private GameObject _radioModel;
        [SerializeField] private Vector3 _hipOffset = new Vector3(-0.27f, -0.62f, 0.08f);
        [SerializeField] private Vector3 _hipEuler = new Vector3(90f, 0f, 0f);
        [SerializeField, Min(0.01f)] private float _grabRadius = 0.09f;
        [SerializeField, TextArea] private string _taskReply = "{guard}, here's what's next. {task}";
        [SerializeField, TextArea] private string _idleReply = "Check the work orders. I put them there for a reason.";
        [SerializeField] private AudioClip _idleReplyVoice;
        [Header("Radio Sounds")]
        [Tooltip("Plays when the guard presses the transmit trigger.")]
        [SerializeField] private AudioClip _chirp;
        [Tooltip("Plays just before a received call or caption.")]
        [SerializeField] private AudioClip _static;

        private readonly Queue<int> _queue = new Queue<int>();
        private IStoryAuthority _equippedIn;
        private bool _taskRequested;
        private bool _held;
        private bool _transmitting;
        private CampfireFriends.Network.CrewVoice _crewVoice;
        private bool _sendingToCrew;
        private Channel _channel;
        private GameObject _model;
        public bool Equipped => Stories.Running && Story != null && ReferenceEquals(_equippedIn, Story);
        private float _showUntil;
        private int _logIndex = -1;
        private AudioClip _squelch;

        private void Awake()
        {
            _squelch = StorySounds.Squelch(7);
            if (_speaker != null) ApplyRadioBand(_speaker.gameObject);
            if (_log != null) _log.Clicked.AddListener(PageLog);
            if (_report != null) _report.Clicked.AddListener(ReportKnocking);
            if (_radioModel != null)
            {
                _model = Instantiate(_radioModel, transform, false);
                foreach (var collider in _model.GetComponentsInChildren<Collider>()) collider.enabled = false;
                _model.SetActive(false);
            }
            HipEquipmentRig.Register(transform, this, _hipOffset, _hipEuler, _grabRadius);
        }

        protected override void OnEnable()
        {
            StoryInteractable.RadioCollectedLocally += Equip;
            base.OnEnable();
        }

        private void OnDestroy()
        {
            if (_squelch != null) Destroy(_squelch);
        }

        private IStoryAuthority _listening;

        protected override void OnBound()
        {
            EndCrewTransmission();
            _transmitting = false;
            _channel = Channel.Crew;
            if (_listening != null) _listening.LineSpoken -= OnLine;
            _queue.Clear();
            _taskRequested = false;
            _logIndex = -1;
            _showUntil = 0f;
            if (_speaker != null) _speaker.Stop();
            _listening = Story;
            _listening.LineSpoken += OnLine;
            RefreshReport();
        }

        protected override void OnDisable()
        {
            EndCrewTransmission();
            if (_crewVoice != null) _crewVoice.SetReceiving(false);
            StoryInteractable.RadioCollectedLocally -= Equip;
            if (_listening != null) _listening.LineSpoken -= OnLine;
            _listening = null;
            base.OnDisable();
        }

        protected override void OnFlag(Night01Flag flag, bool live) => RefreshReport();

        private void OnLine(int line, bool live)
        {
            if (live && Equipped) _queue.Enqueue(line);
        }

        private void Equip(IStoryAuthority story)
        {
            if (ReferenceEquals(story, Story)) _equippedIn = story;
        }

        public void OnHeldChanged(bool held)
        {
            _held = held;
            if (held) return;
            EndCrewTransmission();
            _transmitting = false;
            _taskRequested = false;
        }

        public void OnUsePressed()
        {
            if (!Equipped || !_held) return;
            _transmitting = true;
            _sendingToCrew = _channel == Channel.Crew && _crewVoice != null && _crewVoice.BeginTransmission();
            if (_speaker != null) _speaker.PlayOneShot(_chirp != null ? _chirp : _squelch);
        }

        public void OnUseReleased(bool cancelled)
        {
            if (_transmitting && _channel == Channel.Marty && !cancelled && Equipped) _taskRequested = true;
            EndCrewTransmission();
            _transmitting = false;
        }

        private void EndCrewTransmission()
        {
            if (_sendingToCrew && _crewVoice != null) _crewVoice.EndTransmission();
            _sendingToCrew = false;
        }

        private void ReportKnocking()
        {
            if (CanReport) Story.Raise(Night01Flag.KnocksReported);
        }

        private bool CanReport => Equipped && _held && Story.State.Has(Night01Flag.CabinKnocksPlayed)
            && !Story.State.Has(Night01Flag.KnocksReported);

        private void Update()
        {
            bool carried = Equipped;
            if (_crewVoice == null && Story is CampfireFriends.Network.NetworkStory network)
                _crewVoice = network.Runner.GetComponent<CampfireFriends.Network.CrewVoice>();
            if (carried && _held && !_transmitting && OVRInput.GetDown(OVRInput.RawButton.B, OVRInput.Controller.RTouch))
            {
                _channel = _channel == Channel.Crew ? Channel.Marty : Channel.Crew;
                _taskRequested = false;
                _logIndex = -1;
            }
            if (_crewVoice != null) _crewVoice.SetReceiving(carried && _channel == Channel.Crew);
            if (_model != null) _model.SetActive(carried);
            if (_screen != null) _screen.SetActive(carried && _held);
            if (_text != null) _text.gameObject.SetActive(carried && _held);
            if (_log != null) _log.gameObject.SetActive(carried && _held);
            RefreshReport();
            if (!carried || _text == null) return;

            if (Time.time >= _showUntil && _queue.Count > 0)
            {
                int line = _queue.Dequeue();
                Play(Format(line), _voice != null ? _voice.Clip(line) : null,
                    _voice != null ? _voice.Seconds(line) : Night01Lines.ReadingSeconds(line));
            }
            else if (Time.time >= _showUntil && _taskRequested && _held && !_transmitting)
            {
                _taskRequested = false;
                PlayTaskReply();
            }
            else if (Time.time >= _showUntil && _logIndex < 0)
            {
                string channel = _channel == Channel.Crew ? "CH 1 · CREW" : "CH 2 · MARTY";
                string status = !_transmitting ? "" : _channel == Channel.Crew && !_sendingToCrew
                    ? "\nCREW OFFLINE" : "\nTRANSMITTING";
                _text.text = channel + status;
            }
        }

        private void PlayTaskReply()
        {
            foreach (var task in Stories.LocalTasks(Story))
            {
                if (task.Done) continue;
                PlayReply(_taskReply.Replace("{task}", task.Text)
                    .Replace("{guard}", GuardIdentity.Name(GuardIdentity.Local)), null);
                return;
            }

            PlayReply(_idleReply, _idleReplyVoice);
        }

        private void PlayReply(string caption, AudioClip clip)
        {
            float readingTime = Mathf.Max(4f, caption.Split(' ').Length / 2.6f);
            Play($"<b>{Night01Lines.Speaker}:</b> {caption}", clip, readingTime);
        }

        private void Play(string caption, AudioClip clip, float seconds)
        {
            _logIndex = -1;
            _text.text = caption;
            _showUntil = Time.time + Mathf.Max(seconds, clip != null ? clip.length + 0.15f : 0f);
            if (_speaker == null) return;
            _speaker.PlayOneShot(_static != null ? _static : _squelch);
            if (clip == null) return;
            _speaker.clip = clip;
            _speaker.PlayDelayed(0.15f);
        }

        /// <summary>A walkie's sound: no lows, no highs, a little crunch.</summary>
        internal static void ApplyRadioBand(GameObject speaker)
        {
            Ensure<AudioHighPassFilter>(speaker).cutoffFrequency = 350f;
            Ensure<AudioLowPassFilter>(speaker).cutoffFrequency = 3400f;
            Ensure<AudioDistortionFilter>(speaker).distortionLevel = 0.18f;
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            var existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }

        /// <summary>Steps back one line through tonight's log; past the oldest, back to live.</summary>
        private void PageLog()
        {
            var log = Story?.Log;
            if (!Equipped || !_held || log == null || log.Count == 0 || _text == null) return;

            _logIndex = _logIndex < 0 ? log.Count - 1 : _logIndex - 1;
            if (_logIndex < 0) { _text.text = ""; return; }
            _text.text = $"<size=70%>LOG {_logIndex + 1}/{log.Count}</size>\n{Format(log[_logIndex])}";
            _showUntil = Time.time + 8f;
        }

        private void RefreshReport()
        {
            if (_report == null) return;
            _report.gameObject.SetActive(CanReport);
            _report.Text = "REPORT KNOCKING";
        }

        private static string Format(int line) =>
            Night01Lines.Text.TryGetValue(line, out var text) ? $"<b>{Night01Lines.Speaker}:</b> {text}" : "";
    }
}
