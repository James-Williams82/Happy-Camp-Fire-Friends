using UnityEngine;
using UnityEngine.Playables;

namespace CampfireFriends.Arrival
{
    [System.Serializable]
    public sealed class OpeningCaptionClip : PlayableAsset
    {
        [SerializeField, TextArea] private string _text;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<OpeningCaptionCue>.Create(graph);
            playable.GetBehaviour().Text = _text ?? "";
            return playable;
        }
    }

    public sealed class OpeningCaptionCue : PlayableBehaviour
    {
        public string Text;
    }
}
