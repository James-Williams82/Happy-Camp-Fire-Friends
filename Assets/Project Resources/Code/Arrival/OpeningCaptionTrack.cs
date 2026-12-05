using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace CampfireFriends.Arrival
{
    [TrackClipType(typeof(OpeningCaptionClip))]
    [TrackBindingType(typeof(TMP_Text))]
    public sealed class OpeningCaptionTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject owner, int inputCount)
        {
            return ScriptPlayable<OpeningCaptionMixer>.Create(graph, inputCount);
        }
    }

    public sealed class OpeningCaptionMixer : PlayableBehaviour
    {
        private TMP_Text _target;

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            _target = playerData as TMP_Text;
            if (_target == null) return;

            string caption = "";
            float strongest = 0f;
            for (int i = 0; i < playable.GetInputCount(); i++)
            {
                float weight = playable.GetInputWeight(i);
                if (weight <= strongest) continue;
                strongest = weight;
                var input = (ScriptPlayable<OpeningCaptionCue>)playable.GetInput(i);
                caption = input.GetBehaviour().Text;
            }

            if (_target.text != caption) _target.text = caption;
        }

        public override void OnGraphStop(Playable playable)
        {
            if (_target != null) _target.text = "";
        }
    }
}
