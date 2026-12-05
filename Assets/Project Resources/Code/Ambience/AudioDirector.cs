using System.Collections.Generic;
using CampfireFriends.Shifts;
using UnityEngine;

namespace CampfireFriends.Ambience
{
    public enum AudioState { Exploration, Uneasy, Tension, Chase }

    [DisallowMultipleComponent]
    public sealed class AudioDirector : MonoBehaviour
    {
        [SerializeField] private AudioClip[] _exploration;
        [SerializeField] private AudioClip[] _uneasy;
        [SerializeField] private AudioClip[] _tension;
        [SerializeField] private AudioClip[] _chase;
        [SerializeField] private AudioClip[] _uneasyCues;
        [SerializeField] private AudioClip[] _tensionCues;
        [SerializeField] private AudioClip[] _chaseCues;
        [SerializeField] private AudioClip[] _releaseCues;
        [SerializeField] private AudioClip[] _impactCues;
        [SerializeField] private AudioClip[] _interfaceCues;
        [SerializeField, Range(0, 1)] private float _volume = 0.5f;
        [SerializeField] private bool _nightOnly = true;

        private static readonly float[,] Gains =
        {
            { 0.32f, 0, 0, 0 },
            { 0.23f, 0.25f, 0, 0 },
            { 0.13f, 0.12f, 0.40f, 0 },
            { 0, 0, 0.14f, 0.60f }
        };

        private readonly Dictionary<Object, AudioState> _requests = new Dictionary<Object, AudioState>();
        private readonly List<Object> _expired = new List<Object>();
        private readonly AudioSource[] _beds = new AudioSource[4];
        private readonly bool[] _playing = new bool[4];
        private AudioClip[][] _banks;
        private AudioSource _cue;
        private AudioSource _transition;
        private float _nextTransitionCue;
        private AudioState? _preview;
        private bool _scoreWasAllowed;

        public AudioState State { get; private set; }
        public IReadOnlyList<AudioClip> InterfaceCues => _interfaceCues;

        private void Awake()
        {
            _banks = new[] { _exploration, _uneasy, _tension, _chase };
            for (int i = 0; i < _beds.Length; i++)
                _beds[i] = CreateSource(((AudioState)i).ToString(), true);
            _cue = CreateSource("Cues", false);
            _transition = CreateSource("Transitions", false);
        }

        /// <summary>Request a score state for this client. Gameplay callers must check local player ownership.</summary>
        public void SetState(Object requester, AudioState state)
        {
            if (requester && state >= AudioState.Exploration && state <= AudioState.Chase)
                _requests[requester] = state;
        }

        public void ClearState(Object requester)
        {
            if (!ReferenceEquals(requester, null))
                _requests.Remove(requester);
        }

        public void PlayImpact() => PlayCue(_cue, _impactCues, 0.55f);

        public void PlayInterface(int index)
        {
            if (_cue && isActiveAndEnabled && _interfaceCues != null && index >= 0
                && index < _interfaceCues.Length && _interfaceCues[index])
                _cue.PlayOneShot(_interfaceCues[index], 0.25f * _volume);
        }

        private void Update()
        {
            AudioState next = AudioState.Exploration;
            foreach (var request in _requests)
            {
                if (!request.Key)
                    _expired.Add(request.Key);
                else if (request.Value > next)
                    next = request.Value;
            }
            foreach (var requester in _expired)
                _requests.Remove(requester);
            _expired.Clear();
            if (_nightOnly && ShiftClocks.Current?.Clock?.Phase != ShiftPhase.NightWatch)
            {
                if (_scoreWasAllowed)
                {
                    StopScore();
                    State = AudioState.Exploration;
                    _nextTransitionCue = 0f;
                }
                _scoreWasAllowed = false;
                return;
            }
            _scoreWasAllowed = true;
            next = _preview ?? next;

            if (next != State)
            {
                _transition.Stop();
                if (next == AudioState.Chase || Time.unscaledTime >= _nextTransitionCue)
                {
                    var clips = next < State ? _releaseCues :
                        next == AudioState.Chase ? _chaseCues :
                        next == AudioState.Tension ? _tensionCues : _uneasyCues;
                    PlayCue(_transition, clips, next == AudioState.Chase ? 0.42f : 0.25f);
                    _nextTransitionCue = Time.unscaledTime + 2f;
                }
                State = next;
            }

            for (int i = 0; i < _beds.Length; i++)
                MixLayer(i, Gains[(int)State, i] * _volume);
        }

        private void MixLayer(int index, float target)
        {
            var source = _beds[index];
            if (target > 0 && !_playing[index])
            {
                var clips = _banks[index];
                if (clips == null || clips.Length == 0) return;
                int pick = Random.Range(0, clips.Length);
                if (clips.Length > 1 && clips[pick] == source.clip)
                    pick = (pick + 1) % clips.Length;
                source.clip = clips[pick];
                if (!source.clip) return;
                source.Play();
                _playing[index] = true;
            }
            float fadeRate = target > source.volume && State == AudioState.Chase ? 1f : 0.16f;
            source.volume = Mathf.MoveTowards(source.volume, target, fadeRate * Time.unscaledDeltaTime);
            if (target == 0 && source.volume == 0 && _playing[index])
            {
                source.Stop();
                _playing[index] = false;
            }
        }

        private AudioSource CreateSource(string label, bool loop)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0;
            source.volume = loop ? 0 : 1;
            return source;
        }

        private void PlayCue(AudioSource source, AudioClip[] clips, float gain)
        {
            if (!source || !isActiveAndEnabled || clips == null || clips.Length == 0) return;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip) source.PlayOneShot(clip, gain * _volume);
        }

        private void StopScore()
        {
            for (int i = 0; i < _beds.Length; i++)
            {
                var source = _beds[i];
                if (!_playing[i] || !source) continue;
                source.Stop();
                source.volume = 0;
                _playing[i] = false;
            }
            if (_transition) _transition.Stop();
        }

        private void OnDisable()
        {
            StopScore();
            if (_cue) _cue.Stop();
            _preview = null;
            State = AudioState.Exploration;
            _scoreWasAllowed = false;
        }

        [ContextMenu("Preview/Clear")]
        private void ClearPreview() => _preview = null;

        [ContextMenu("Preview/Exploration")]
        private void PreviewExploration() => Preview(AudioState.Exploration);

        [ContextMenu("Preview/Uneasy")]
        private void PreviewUneasy() => Preview(AudioState.Uneasy);

        [ContextMenu("Preview/Tension")]
        private void PreviewTension() => Preview(AudioState.Tension);

        [ContextMenu("Preview/Chase")]
        private void PreviewChase() => Preview(AudioState.Chase);

        private void Preview(AudioState state)
        {
            if (Application.isPlaying) _preview = state;
        }
    }
}
