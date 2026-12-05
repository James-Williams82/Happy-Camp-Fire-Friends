using UnityEngine;
using TMPro;

namespace PredatorModuleNS
{
    public class EnterSeconds : MonoBehaviour
    {
        public TextMeshProUGUI textUI;
        public AudioSource bellAudio;

        void Update()
        {
            if (PredatorDirector.instance.state != PredatorDirector.State.Wait) 
            {
                textUI.transform.gameObject.SetActive(false);
                return;
            }

            textUI.transform.gameObject.SetActive(true);
            textUI.text = $"Predator AI will enter in {Mathf.Ceil(PredatorDirector.instance.timeUntilEnter)} seconds";
        }

        public void PlayBell()
        {
            if (bellAudio == null) return;
            bellAudio.Play();
        }
    }
}