using UnityEngine;

namespace PredatorModuleNS
{
    public class PlaySuspicousAudio : MonoBehaviour
    {
        public AudioClip[] audios;
        BlazeAI blaze;
        bool isPlayed;

        void Start()
        {
            blaze = GetComponent<BlazeAI>();
        }

        public void PlayAudio()
        {
            if (isPlayed) return;
            if (blaze.agentAudio.isPlaying) return;
            if (audios.Length == 0) return;

            int rand = Random.Range(0, audios.Length - 1);
            blaze.PlayAudio(audios[rand]);
            isPlayed = true;
        }

        public void ResetAudioFlag()
        {
            isPlayed = false;
        }
    }
}