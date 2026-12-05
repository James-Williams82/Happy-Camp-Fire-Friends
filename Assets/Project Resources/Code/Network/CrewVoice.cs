using System.Collections.Generic;
using Photon.Voice.Fusion;
using Photon.Voice.Unity;
using UnityEngine;

namespace CampfireFriends.Network
{
    /// <summary>One Photon Voice room per Fusion session, with local push-to-talk.</summary>
    public sealed class CrewVoice : FusionVoiceClient
    {
        private readonly List<AudioSource> _receivers = new List<AudioSource>();
        private Recorder _microphone;
        private bool _receiving;

        protected override void Start()
        {
            _microphone = gameObject.AddComponent<Recorder>();
            _microphone.RecordingEnabled = false;
            _microphone.TransmitEnabled = false;
            base.Start();
            AddRecorder(_microphone);
        }

        public bool BeginTransmission()
        {
            if (_microphone == null || !Client.InRoom) return false;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
                return true;
            }
#endif
            _microphone.RecordingEnabled = true;
            _microphone.TransmitEnabled = true;
            return true;
        }

        public void EndTransmission()
        {
            if (_microphone == null) return;
            _microphone.TransmitEnabled = false;
            _microphone.RecordingEnabled = false;
        }

        public void SetReceiving(bool receiving)
        {
            if (_receiving == receiving) return;
            _receiving = receiving;
            foreach (var source in _receivers)
                if (source != null) source.mute = !receiving;
        }

        protected override Speaker InstantiateSpeakerForRemoteVoice(int playerId, byte voiceId, object userData)
        {
            if (userData != null) return base.InstantiateSpeakerForRemoteVoice(playerId, voiceId, userData);

            var output = new GameObject("Crew radio receive");
            output.transform.SetParent(transform, false);
            var source = output.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.mute = !_receiving;
            Story.RadioPanel.ApplyRadioBand(output);
            var speaker = output.AddComponent<Speaker>();
            _receivers.Add(source);
            speaker.OnRemoteVoiceRemoveAction += _ =>
            {
                _receivers.Remove(source);
                Destroy(output);
            };
            return speaker;
        }
    }
}
