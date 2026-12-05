using UnityEngine;
using UnityEngine.UI;

namespace Lumi.Samples
{
    public class LightIndicatorUI : MonoBehaviour
    {
        public LightDetector lumiLightDetector;
        public Image barUIImage;
        
        [Range(0f, 20f)] public float intensityMin = 0f;
        [Range(0f, 20f)] public float intensityMax = 0f;
        public bool useIntensityRemapCurve = false;
        public AnimationCurve intensityRemapCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        
        private void Update()
        {
            if (lumiLightDetector == null)
            {
                return;
            }

            float sampledLightAmount = lumiLightDetector.Output;

            if (barUIImage == null)
            {
                return;
            }
            
            barUIImage.fillAmount = sampledLightAmount;
        }
    }
}