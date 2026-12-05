using UnityEngine;

namespace CampfireFriends.Story
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class MotorAudio : StoryListener
    {
        public enum MotorState { Off, Starting, Running, Stopping, Failed }

        [SerializeField] private long _startFlag;
        [SerializeField] private AudioClip _startup;
        [SerializeField] private AudioClip _running;
        [SerializeField] private AudioClip _powerDown;
        [SerializeField] private AudioClip _failedStart;

        private AudioSource _source;
        public MotorState State { get; private set; }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
        }

        protected override void OnBound()
        {
            if (_startFlag != 0 && Story.State.Has((Night01Flag)_startFlag))
                SetState(MotorState.Running, _running, loop: true);
            else
                SetState(MotorState.Off, null);
        }

        protected override void OnFlag(Night01Flag flag, bool live)
        {
            if (live && _startFlag != 0 && flag == (Night01Flag)_startFlag) StartMotor();
        }

        [ContextMenu("Preview/Start")]
        public void StartMotor()
        {
            if (!Application.isPlaying || !isActiveAndEnabled
                || State == MotorState.Starting || State == MotorState.Running) return;
            if (_startup) SetState(MotorState.Starting, _startup);
            else SetState(MotorState.Running, _running, loop: true);
        }

        [ContextMenu("Preview/Power Down")]
        public void StopMotor()
        {
            if (!Application.isPlaying || !isActiveAndEnabled
                || (State != MotorState.Running && State != MotorState.Starting)) return;
            SetState(_powerDown ? MotorState.Stopping : MotorState.Off, _powerDown);
        }

        [ContextMenu("Preview/Failed Start")]
        public void FailToStart()
        {
            if (!Application.isPlaying || !isActiveAndEnabled
                || (State != MotorState.Off && State != MotorState.Failed)) return;
            SetState(_failedStart ? MotorState.Failed : MotorState.Off, _failedStart);
        }

        private void Update()
        {
            if (AudioListener.pause || _source.isPlaying) return;
            if (State == MotorState.Starting)
                SetState(MotorState.Running, _running, loop: true);
            else if (State == MotorState.Stopping || State == MotorState.Failed)
                SetState(MotorState.Off, null);
        }

        private void SetState(MotorState state, AudioClip clip, bool loop = false)
        {
            State = state;
            _source.Stop();
            _source.loop = loop;
            _source.clip = clip;
            if (clip) _source.Play();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_source) SetState(MotorState.Off, null);
        }
    }
}
