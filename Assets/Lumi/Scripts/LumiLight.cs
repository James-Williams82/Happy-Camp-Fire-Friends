using UnityEngine;
using UnityEngine.Serialization;

#if RP_URP
using UnityEngine.Rendering.Universal;
#elif RP_HDRP
using UnityEngine.Rendering.HighDefinition;
#endif

namespace Lumi
{
    [RequireComponent(typeof(Light))]
    public class LumiLight : MonoBehaviour
    {
        public Light Light { get; set; }
        public LayerMask raycastMask = 1 << 0;
        public bool lightCookies = true;
        public bool transparencySupport = false;
        public ShadowOcclusionMode shadowOcclusion = ShadowOcclusionMode.OnIfLightRendersShadows;
        public bool activeIfLightDisabled = false;
        
        public enum ShadowOcclusionMode
        {
            OnIfLightRendersShadows,
            ForcedOn,
            ForcedOff
        }
        
#if RP_URP
        public UniversalAdditionalLightData additionalLightData { get; set; }
#elif RP_HDRP
        public HDAdditionalLightData additionalLightData { get; set; }
#endif
        public float CookieSize { get; set; }

        private void Awake()
        {
            SetupData();
        }
        
#if UNITY_EDITOR
        private void OnValidate()
        {
            SetupData();
        }
#endif

        private void SetupData()
        {
            if (Light == null)
            {
                this.Light = GetComponent<Light>();
            }
            
#if RP_URP
            if (additionalLightData == null)
            {
                additionalLightData = GetComponent<UniversalAdditionalLightData>();
            }
#elif RP_HDRP
            if (additionalLightData == null)
            {
                additionalLightData = GetComponent<HDAdditionalLightData>();
            }
#endif

            if (Light != null)
            {
                CookieSize = Light.cookieSize;
            }
        }
    }
}