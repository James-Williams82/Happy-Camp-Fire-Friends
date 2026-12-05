using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace Lumi
{
    [ExecuteAlways]
    public class LightDetector : MonoBehaviour
    {
        public List<Transform> samplePoints;
        public List<LumiLight> lights;

        public bool realtimeLightSampling = true;
        public BakedLightMode bakedLightSampling = LightDetector.BakedLightMode.LightProbes;
        
        public LightmapEncodingQuality lightmapEncodingQuality = LightmapEncodingQuality.High;
        public Color lightmapFallbackColor = Color.black;
        
        public bool perceivedBrightness = true;
        public LightSampleEvaluationMode lightSampleEvaluationMode = LightSampleEvaluationMode.Average;
        [Range(0, 8)] public float bakedLightIntensity = 1f;
        [Range(1, 10)] public int transparencyMaxRays = 1;

        public OutputMode outputMode = OutputMode.Lightness;
        public float whitePoint = 1f;
        
        public bool normalizeOutput = false;
        public Vector2 remapFromRange = new Vector2(0f, 1f);
        
        public AdjustmentMode adjustmentMode = AdjustmentMode.None; 
        public float postAdjustmentPow = 1 /2.2f;
        public AnimationCurve postAdjustmentCurve = AnimationCurve.Linear(0, 0 ,1 ,1);
        
        public LayerMask lightmapRayMask = 1 << 0;
        [Range(0.01f, 50f)] public float lightmapRayDistance = 2f;
        public bool sampleFromDirection = false;

        public bool runInEditor;
        [SerializeField] private bool drawSamplePointGizmos = true;
        [Range(0.01f, 1)] [SerializeField] private float samplePointGizmoSize = 0.1f;
        
        public float Output { get; private set; }
        public LumiColor FinalLumiColor { get; private set; }
        public Color FinalColor { get; private set; }

        private SphericalHarmonicsL2 harmonics;
        private Vector3[] harmonicsDir = new Vector3[1];
        private Color[] harmonicsDirCol = new Color[1];
        private RenderPipeline activePipeline;
        
        [System.Serializable] 
        public struct LumiSampleGroup
        {
            public List<Transform> samplePoints;
        }

        [System.Serializable]
        public struct LumiColor
        {
            public float r;
            public float g;
            public float b;
            
            public LumiColor(float red, float green, float blue)
            {
                r = red;
                g = green;
                b = blue;
            }

            public LumiColor(Color color)
            {
                r = color.r;
                g = color.g;
                b = color.b;
            }

            public static LumiColor operator +(LumiColor a, LumiColor b)
            {
                return new LumiColor(a.r + b.r, a.g + b.g, a.b + b.b);
            }
            
            public static LumiColor operator *(LumiColor a, float scalar)
            {
                return new LumiColor(a.r * scalar, a.g * scalar, a.b * scalar);
            }
            
            public static LumiColor operator *(float scalar, LumiColor a)
            {
                return new LumiColor(a.r * scalar, a.g * scalar, a.b * scalar);
            }
            
            public static LumiColor operator *(LumiColor a, LumiColor b)
            {
                return new LumiColor(a.r * b.r, a.g * b.g, a.b * b.b);
            }
            
            public static LumiColor operator /(LumiColor a, float scalar)
            {
                return new LumiColor(a.r / scalar, a.g / scalar, a.b / scalar);
            }
            
            public override string ToString()
            {
                return r + ", " + g + ", " + b;
            }
            
            public Color ToColor()
            {
                float maxComponent = Mathf.Max(r, g);
                maxComponent = Mathf.Max(maxComponent, b);
                
                if (maxComponent > 1f)
                {
                    float factor = 1f / maxComponent;
                    return new Color(r * factor, g * factor, b * factor, 1f);
                }
                
                return new Color(r, g, b, 1f);
            }
            
            public static LumiColor black
            {
                get { return new LumiColor(0f, 0f, 0f); }
            }
            
            public static LumiColor white
            {
                get { return new LumiColor(1f, 1f, 1f); }
            }

            public float ToLuminance(bool perceivedBrightness = true)
            {
                float tempR = r;
                float tempG = g;
                float tempB = b;
                
                if (QualitySettings.activeColorSpace == ColorSpace.Gamma)
                {
                    tempR = Mathf.GammaToLinearSpace(r);
                    tempG = Mathf.GammaToLinearSpace(g);
                    tempB = Mathf.GammaToLinearSpace(b);
                }
                
                if (perceivedBrightness)
                {
                    return ((tempR * RedCoef) + (tempG * GreenCoef) + (tempB * BlueCoef));
                }

                return (tempR + tempG + tempB) / 3f;
            }
        }
        
        public enum OutputMode
        {
            Luminance,
            Lightness
        }
        
        public enum AdjustmentMode
        {
            None,
            Power,
            Curve
        }
        
        public enum LightmapEncodingQuality
        {
            Low,
            Medium,
            High
        }

        public enum BakedLightMode
        {
            None,
            LightProbes,
            Lightmap
        }

        public enum LightSampleEvaluationMode
        {
            Average,
            Max
        }

        public enum RenderPipeline
        {
            BIRP,
            URP,
            HDRP
        }

        private const float RedCoef = 0.2126f;
        private const float GreenCoef = 0.7152f;
        private const float BlueCoef = 0.0722f;
        private const float LightmapRGBMScale = 5.0f;
        private const float LightmapdLDRScale = 2.0f;
        private static readonly int propCutoff = Shader.PropertyToID("_Cutoff");
        private static readonly int propMainTex = Shader.PropertyToID("_MainTex");
        private static readonly int propAlphaClip = Shader.PropertyToID("_AlphaClip");
        private static readonly int propMode = Shader.PropertyToID("_Mode");
        private static readonly int propAlphaCutoffEnable = Shader.PropertyToID("_AlphaCutoffEnable");
        private static readonly int propAlphaCutoff = Shader.PropertyToID("_AlphaCutoff");

        void OnEnable()
        {
            activePipeline = GetActiveRenderPipeline();
        }
        
        void Update()
        {
            if (Application.isPlaying || runInEditor)
            {
                PerformSampling();
            }
        }

        private bool LumiLightIsEnabled(LumiLight lumiLight)
        {
            return lumiLight != null && lumiLight.enabled && lumiLight.Light != null &&
                   lumiLight.Light.gameObject.activeSelf;
        }

        private LumiColor EvaluateRealtimeLights(Transform samplePoint)
        {
            LumiColor allLightIntensity = LumiColor.black;
            foreach (LumiLight lumiLight in lights)
            {
                if (!LumiLightIsEnabled(lumiLight))
                {
                    continue;
                }
                        
                Light light = lumiLight.Light;
                if (light == null || !light.gameObject.activeSelf) continue;
                if (!light.enabled && !lumiLight.activeIfLightDisabled) continue;

                switch (light.type)
                {
                    case LightType.Directional:
                        allLightIntensity += SampleDirectionalLight(lumiLight, samplePoint);
                        break;
                    case LightType.Point:
                        allLightIntensity += SamplePointLight(lumiLight, samplePoint);
                        break;
                    case LightType.Spot:
                        allLightIntensity += SampleSpotLight(lumiLight, samplePoint);
                        break;
                }
            }

            return allLightIntensity;
        }
        public void PerformSampling()
        {
            if (!realtimeLightSampling && bakedLightSampling == BakedLightMode.None)
            {
                return;
            }

            int sampleCount = 0;
            Output = 0;
            FinalLumiColor = LumiColor.black;
            
            foreach (Transform samplePoint in samplePoints)
            {
                LumiColor sampleLumiColor = LumiColor.black;
                
                if (samplePoint == null || samplePoint.transform == null)
                {
                    continue;
                }
                
                if (realtimeLightSampling)
                {
                    sampleLumiColor += EvaluateRealtimeLights(samplePoint);
                }
                
                if (bakedLightSampling == BakedLightMode.LightProbes)
                {
                    sampleLumiColor += SampleLightProbes(samplePoint);
                }
                else if (bakedLightSampling == BakedLightMode.Lightmap)
                {
                    sampleLumiColor += SampleLightmap(samplePoint);
                }

                FinalLumiColor += sampleLumiColor;
                
                float sampleLuminance = sampleLumiColor.ToLuminance(perceivedBrightness);
                float sampleOutput = sampleLuminance;

                if (outputMode == OutputMode.Lightness)
                {
                    float normalizedLuminance = sampleLuminance / whitePoint;
                
                    float f;
                    if (normalizedLuminance > 0.008856f)
                    {
                        f = Mathf.Pow(normalizedLuminance, 1.0f / 3.0f);
                    }
                    else
                    {
                        f = (7.787f * normalizedLuminance) + (16.0f / 116.0f);
                    }

                    float sampleLightness = (116.0f * f - 16.0f) / 100.0f;

                    sampleOutput = sampleLightness;
                }

                sampleOutput = Mathf.LinearToGammaSpace(sampleOutput);
                
                if (outputMode == OutputMode.Luminance && normalizeOutput)
                {
                    sampleOutput = NormalizeIntensity(sampleOutput);
                }
                
                if (lightSampleEvaluationMode == LightSampleEvaluationMode.Max)
                {
                    Output = Mathf.Max(Output, sampleOutput);
                }
                else
                {
                    Output += sampleOutput;
                }
                
                sampleCount++;
            }

            if (lightSampleEvaluationMode == LightSampleEvaluationMode.Average)
            {
                Output = (sampleCount > 0) ? Output / sampleCount : 0f;
            }
            
            FinalLumiColor = (sampleCount > 0) ? FinalLumiColor / sampleCount : LumiColor.black;
            
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                FinalColor = new LumiColor(Mathf.LinearToGammaSpace(FinalLumiColor.r), Mathf.LinearToGammaSpace(FinalLumiColor.g), Mathf.LinearToGammaSpace(FinalLumiColor.b)).ToColor();
            }
            else
            {
                FinalColor = FinalLumiColor.ToColor();
            }

            switch (adjustmentMode)
            {
                case AdjustmentMode.Power:
                    Output = Mathf.Pow(Output, postAdjustmentPow);
                    break;
                case AdjustmentMode.Curve:
                    Output = postAdjustmentCurve.Evaluate(Mathf.Clamp01(Output));
                    break;
            }

            if (outputMode == OutputMode.Lightness || normalizeOutput)
            {
                Output = Mathf.Clamp01(Output);
            }
        }
        
        private float NormalizeIntensity(float intensity)
        {
            return Remap(intensity, remapFromRange.x, remapFromRange.y, 0, 1);
        }
        
        static float Remap(float value, float fromMin, float fromMax, float toMin, float toMax)
        {
            float clampedValue = Mathf.Max(fromMin, Mathf.Min(value, fromMax));
            float t = (clampedValue - fromMin) / (fromMax - fromMin);
            
            return toMin + t * (toMax - toMin);
        }

        private void OnDrawGizmos()
        {
            if (!drawSamplePointGizmos)
            {
                return;
            }

            foreach (Transform samplePoint in samplePoints)
            {
                if (samplePoint == null || samplePoint.transform == null)
                {
                    continue;
                }
                
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(samplePoint.transform.position, samplePointGizmoSize);
            }
        }
        
        RenderPipeline GetActiveRenderPipeline()
        {
            string type = null;
            if (QualitySettings.renderPipeline != null)
            {
                type = QualitySettings.renderPipeline.GetType().ToString();
            }
            else if(GraphicsSettings.defaultRenderPipeline != null)
            {
                type = GraphicsSettings.defaultRenderPipeline.GetType().ToString();
            }

            if (type == null)
            {
                return RenderPipeline.BIRP;
            }
            
            if (type == "UnityEngine.Rendering.HighDefinition.HDRenderPipelineAsset")
            {
                return RenderPipeline.HDRP;
            }
            
            return RenderPipeline.URP;
        }

        private float TransparencyTest(LumiLight lumiLight, RaycastHit hit, Vector3 samplePoint, LayerMask layerMask)
        {
            float rayIntensity = 1f;

            if (!lumiLight.transparencySupport)
            {
                return 0f;
            }
            
            for (int rayCount = 0; rayCount < transparencyMaxRays; rayCount++)
            {
                Renderer renderer = hit.collider.GetComponent<Renderer>();
                if (renderer == null || renderer.sharedMaterial == null)
                {
                    return 0f;
                }
            
                Material hitMaterial = renderer.sharedMaterial;

#if !RP_URP && !RP_HDRP
                // BIRP transparent material shadow support
                if (hitMaterial.HasProperty(propMode) && Mathf.Approximately(hitMaterial.GetFloat(propMode), 3f))
                {
                    Color texColor = hitMaterial.color;
                    
                    float materialOpacity = texColor.a;
                        
                    Texture2D transparentMainTex = hitMaterial.mainTexture as Texture2D;
                    if (transparentMainTex != null && transparentMainTex.isReadable)
                    {
                        Vector2 offset = hitMaterial.mainTextureOffset;
                        Vector2 scale = hitMaterial.mainTextureScale;

                        Vector2 uv = hit.textureCoord * scale + offset;

                        Color pixelColor = transparentMainTex.GetPixelBilinear(uv.x, uv.y);

                        materialOpacity = texColor.a * pixelColor.a;
                    }
                        
                    bool passed = (materialOpacity < 1f);
                    if (passed)
                    {
                        rayIntensity = Mathf.Clamp01(rayIntensity - materialOpacity);
     
                        Vector3 direction = samplePoint - hit.point;
                        float distance = direction.magnitude;
                        Vector3 directionNorm = direction.normalized;
                        Vector3 rayStartOffset = directionNorm * 0.01f;

                        bool followUpRayHit = Physics.Raycast(hit.point + rayStartOffset, directionNorm,
                            out RaycastHit hit2, distance, layerMask);
                        hit = hit2;

                        if (!followUpRayHit)
                        {
                            return rayIntensity;
                        }

                        continue;
                    }
                        
                    return 0f;
                }
#endif

                if (activePipeline == RenderPipeline.HDRP)
                {
                    if (!hitMaterial.HasProperty(propAlphaCutoffEnable) || hitMaterial.GetFloat(propAlphaCutoffEnable) == 0f)
                    {
                        return 0f;
                    }
                }
                else if (activePipeline == RenderPipeline.URP)
                {
                    if (!hitMaterial.HasProperty(propAlphaClip) || hitMaterial.GetFloat(propAlphaClip) == 0f)
                    {
                        return 0f;
                    }
                }
                else
                {
                    if (!hitMaterial.HasProperty(propMode) || !Mathf.Approximately(hitMaterial.GetFloat(propMode), 1f))
                    {
                        return 0f;
                    }
                }

                float cutoff = 0.5f;

                if (activePipeline == RenderPipeline.HDRP)
                {
                    if (hitMaterial.HasProperty(propAlphaCutoff))
                    {
                        cutoff = hitMaterial.GetFloat(propAlphaCutoff);
                    }
                }
                else
                {
                    if (hitMaterial.HasProperty(propCutoff))
                    {
                        cutoff = hitMaterial.GetFloat(propCutoff);
                    }
                }
            
                if (!hitMaterial.HasProperty(propMainTex))
                {
                    return 0f;
                }
            
                Texture2D mainTex = hitMaterial.mainTexture as Texture2D;
                if (mainTex != null && mainTex.isReadable)
                {
                    Vector2 offset = hitMaterial.mainTextureOffset;
                    Vector2 scale = hitMaterial.mainTextureScale;
                
                    Vector2 uv = hit.textureCoord * scale + offset;
                
                    Color pixelColor = mainTex.GetPixelBilinear(uv.x, uv.y);
                    bool passed = (pixelColor.a < cutoff);

                    if (passed)
                    {
                        Vector3 direction = samplePoint - hit.point;
                        float distance = direction.magnitude;
                        Vector3 directionNorm = direction.normalized;
                        Vector3 rayStartOffset = directionNorm * 0.01f;
                        
                        bool followUpRayHit = Physics.Raycast(hit.point + rayStartOffset, directionNorm, out RaycastHit hit2, distance, layerMask);
                        hit = hit2;

                        if (!followUpRayHit)
                        {
                            return rayIntensity;
                        }
                    }
                }
            }
            return 0f;
        }

        public LumiColor SampleDirectionalLightCookie(LumiLight lumiLight, Vector3 samplePoint, Vector3 direction)
        {
            Light light = lumiLight.Light;
            Texture2D cookie = light.cookie as Texture2D;
            if (cookie == null)
            {
                return LumiColor.white;
            }
            
            Transform lightTransform = light.transform;
            Vector3 lightSpacePoint = lightTransform.InverseTransformPoint(samplePoint);
            Vector2 lightSpacePointAdj = new Vector2(lightSpacePoint.x, lightSpacePoint.y);
            
            Vector2 tiling = Vector2.one * light.cookieSize;
            Vector2 offset = Vector2.zero;
            
#if RP_URP
            if (activePipeline != RenderPipeline.BIRP)
            {
                tiling = lumiLight.additionalLightData.lightCookieSize;
                offset = lumiLight.additionalLightData.lightCookieOffset;
            }
#elif RP_HDRP
            if (activePipeline != RenderPipeline.BIRP)
            {
                tiling = new Vector2(lumiLight.additionalLightData.shapeWidth, lumiLight.additionalLightData.shapeHeight);
            }
#endif
            
            Vector2 uv = new Vector2(
                0.5f + (lightSpacePointAdj.x / tiling.x) - (offset.x / tiling.x),
                0.5f + (lightSpacePointAdj.y / tiling.y) - (offset.y / tiling.x)
            );
            
            Color color = cookie.GetPixelBilinear(uv.x, uv.y);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear && cookie.isDataSRGB)
            {
                color = color.linear;
            }
            
            LumiColor result = new LumiColor(color * color.a);
            
            return result;
        }

        private bool LumiLightIsShadowChecking(LumiLight lumiLight)
        {
            if (lumiLight.shadowOcclusion == LumiLight.ShadowOcclusionMode.OnIfLightRendersShadows && lumiLight.Light.shadows != LightShadows.None)
            {
                return true;
            }
            
            if (lumiLight.shadowOcclusion == LumiLight.ShadowOcclusionMode.ForcedOn)
            {
                return true;
            }

            return false;
        }

        public LumiColor SampleDirectionalLight(LumiLight lumiLight, Transform samplePoint)
        {
            Transform sampleTransform = samplePoint.transform;
            Vector3 samplePointPos = sampleTransform.position;
            Light light = lumiLight.Light;
            
            Vector3 rayDirectionNorm = -light.transform.forward;
            float lightDirFactor = 1f;
            if (sampleFromDirection)
            {
                lightDirFactor = Vector3.Dot(rayDirectionNorm, sampleTransform.forward);
                lightDirFactor = Mathf.Max(lightDirFactor, 0);
                if (lightDirFactor == 0)
                {
                    return LumiColor.black;
                }
            }
            
            if (!LumiLightIsShadowChecking(lumiLight))
            {
                return LumiColor.black;
            }
            
            Color color = light.color;
            
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                color = color.linear;
            }
            
#if RP_URP || RP_HDRP
            if (QualitySettings.activeColorSpace == ColorSpace.Linear && light.useColorTemperature)
            {
                color *= Mathf.CorrelatedColorTemperatureToRGB(light.colorTemperature).linear;
            }
#endif
            
            LumiColor sampledColor = new LumiColor(color) * light.intensity;
            
            Vector3 sunPos = samplePointPos + rayDirectionNorm * 8000f;

            float rayIntensity = 1f;
            if (Physics.Linecast(sunPos, samplePointPos,  out RaycastHit hit, lumiLight.raycastMask))
            {
                rayIntensity = TransparencyTest(lumiLight, hit, samplePointPos, lumiLight.raycastMask);
                if (Mathf.Approximately(rayIntensity, 0f))
                {
                    return LumiColor.black;
                }
            }
            
            if (lumiLight.lightCookies && light.cookie != null)
            {
                LumiColor cookieColor = SampleDirectionalLightCookie(lumiLight, samplePointPos, rayDirectionNorm);
                sampledColor *= cookieColor;
            }

            sampledColor *= lightDirFactor * rayIntensity;
            return sampledColor;
        }
        
        public LumiColor SamplePointLightCookie(Light light, Vector3 direction)
        {
            direction = light.transform.InverseTransformDirection(direction);
            
            Cubemap cookie = light.cookie as Cubemap;
            if (cookie == null) return LumiColor.white;
            
            CubemapFace cubemapFace;
            Vector3 absDirection = new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z));
            
            if (absDirection.x >= absDirection.y && absDirection.x >= absDirection.z)
                cubemapFace = direction.x > 0 ? CubemapFace.PositiveX : CubemapFace.NegativeX;
            else if (absDirection.y >= absDirection.x && absDirection.y >= absDirection.z)
                cubemapFace = direction.y > 0 ? CubemapFace.PositiveY : CubemapFace.NegativeY;
            else
                cubemapFace = direction.z > 0 ? CubemapFace.PositiveZ : CubemapFace.NegativeZ;
            
            Vector2 uv = Vector2.zero;
            switch (cubemapFace)
            {
                case CubemapFace.PositiveX:
                    uv.x = (direction.z / direction.x + 1.0f) * 0.5f;
                    uv.y = (direction.y / direction.x + 1.0f) * 0.5f;
                    break;
                case CubemapFace.NegativeX:
                    uv.x = (-direction.z / direction.x + 1.0f) * 0.5f;
                    uv.y = (direction.y / direction.x + 1.0f) * 0.5f;
                    break;
                case CubemapFace.PositiveY:
                    uv.x = (direction.x / direction.y + 1.0f) * 0.5f;
                    uv.y = (-direction.z / direction.y + 1.0f) * 0.5f;
                    break;
                case CubemapFace.NegativeY:
                    uv.x = (direction.x / direction.y + 1.0f) * 0.5f;
                    uv.y = (direction.z / direction.y + 1.0f) * 0.5f;
                    break;
                case CubemapFace.PositiveZ:
                    uv.x = (direction.x / direction.z + 1.0f) * 0.5f;
                    uv.y = (direction.y / direction.z + 1.0f) * 0.5f;
                    break;
                case CubemapFace.NegativeZ:
                    uv.x = (-direction.x / direction.z + 1.0f) * 0.5f;
                    uv.y = (direction.y / direction.z + 1.0f) * 0.5f;
                    break;
            }
            
            int pixelX = Mathf.Clamp((int)(uv.x * cookie.width), 0, cookie.width - 1);
            int pixelY = Mathf.Clamp((int)(uv.y * cookie.height), 0, cookie.height - 1);

            Color color = cookie.GetPixel(cubemapFace, pixelX, pixelY);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear && cookie.isDataSRGB)
            {
                color = color.linear;
            }

            LumiColor result = new LumiColor(color * color.a);

            return result;
        }

        public LumiColor SamplePointLight(LumiLight lumiLight, Transform samplePoint)
        {
            Transform sampleTransform = samplePoint.transform;
            Vector3 samplePointPos = sampleTransform.position;
            Light light = lumiLight.Light;
            Transform lightTransform = light.transform;
            Vector3 rayDirectionMag = samplePointPos - lightTransform.position;
            float lightDistance = rayDirectionMag.magnitude;
            if (lightDistance > light.range)
            {
                return LumiColor.black;
            }
            
            Vector3 rayDirectionNorm = rayDirectionMag.normalized;
            float lightDirFactor = 1f;
            if (sampleFromDirection)
            {
                lightDirFactor = Vector3.Dot(-rayDirectionNorm, sampleTransform.forward);
                lightDirFactor = Mathf.Max(lightDirFactor, 0);
                if (lightDirFactor == 0)
                {
                    return new LumiColor();
                }
            }

            float rayIntensity = 1f;
            if (LumiLightIsShadowChecking(lumiLight))
            {
                if (Physics.Raycast(
                        lightTransform.position, 
                        rayDirectionNorm, 
                        out RaycastHit hit, 
                        lightDistance, 
                        lumiLight.raycastMask))
                {
                    rayIntensity = TransparencyTest(lumiLight, hit, samplePointPos, lumiLight.raycastMask);
                    if (Mathf.Approximately(rayIntensity, 0f))
                    {
                        return LumiColor.black;
                    }
                }
            }

            float distanceSqr = Mathf.Max(rayDirectionMag.sqrMagnitude, 0.00001f);
            float rangeAttenuation = CalculateRangeAttenuation(light.range, distanceSqr, lightDistance);

            Color color = light.color;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                color = color.linear;
            }
            
#if RP_URP || RP_HDRP
            if (QualitySettings.activeColorSpace == ColorSpace.Linear && light.useColorTemperature)
            {
                color *= Mathf.CorrelatedColorTemperatureToRGB(light.colorTemperature).linear;
            }
#endif
            
            LumiColor result = new LumiColor(color) * light.intensity * rangeAttenuation * lightDirFactor * rayIntensity;
            
            if (lumiLight.lightCookies && light.cookie != null)
            {
                LumiColor cookieIntensity = SamplePointLightCookie(light, rayDirectionNorm);
                result *= cookieIntensity;
            }

            return result;
        }
        
        public LumiColor SampleSpotlightCookie(Light light, Transform samplePoint)
        {
            Vector3 samplePointPos = samplePoint.transform.position;
            Texture2D cookie = light.cookie as Texture2D;
            
            if (cookie == null) return LumiColor.black;
            
            Vector3 localPosition = light.transform.InverseTransformPoint(samplePointPos);
            
            float distance = localPosition.z;
            if (distance < 0 || distance > light.range) return LumiColor.black;;
            
            float halfSpotAngle = light.spotAngle * 0.5f;
            float radiusAtDistance = Mathf.Tan(halfSpotAngle * Mathf.Deg2Rad) * distance;

            float x = localPosition.x / radiusAtDistance * 0.5f + 0.5f;
            float y = localPosition.y / radiusAtDistance * 0.5f + 0.5f;
            
            if (x < 0 || x > 1 || y < 0 || y > 1) return LumiColor.black;;

            
            Color color = cookie.GetPixelBilinear(x, y);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear && cookie.isDataSRGB)
            {
                color = color.linear;
            }
            
            LumiColor result = new LumiColor(color * color.a);
            
            return result;
        }
        
        private float CalculateRangeAttenuation(float lightRange, float distanceSqr, float distanceToLight)
        {
            if (activePipeline == RenderPipeline.BIRP)
            {
                return (lightRange - distanceToLight) / lightRange;
            }
            
            float inverseSquareRange = 1f / Mathf.Max(lightRange * lightRange, 0.00001f);
            float rangeAttenuation = Mathf.Sqrt(Mathf.Min(1.0f - Mathf.Sqrt(distanceSqr * inverseSquareRange), 1));
            float attenuation = rangeAttenuation / distanceSqr;
            
            return Mathf.Min(1, attenuation);
        }

        public LumiColor SampleSpotLight(LumiLight lumiLight, Transform samplePoint)
        {
            Transform sampleTransform = samplePoint.transform;
            Vector3 samplePointPos = sampleTransform.position;
            Light light = lumiLight.Light;
            Transform lightTransform = light.transform;
            Vector3 rayDirectionMag = samplePointPos - lightTransform.position;
            float lightDistance = rayDirectionMag.magnitude;
            if (lightDistance > light.range)
            {
                return LumiColor.black;
            }

            Vector3 rayDirectionNorm = rayDirectionMag.normalized;
            float lightDirFactor = 1f;
            if (sampleFromDirection)
            {
                lightDirFactor = Vector3.Dot(-rayDirectionNorm, sampleTransform.forward);
                lightDirFactor = Mathf.Max(lightDirFactor, 0);
                if (lightDirFactor == 0)
                {
                    return LumiColor.black;
                }
            }
            
            float outerCos = Mathf.Cos(Mathf.Deg2Rad * 0.5f * light.spotAngle);
            float forwardDotRay = Vector3.Dot(lightTransform.forward, rayDirectionNorm);
            if (forwardDotRay < outerCos)
            {
                return LumiColor.black;
            }

            float rayIntensity = 1f;
            if (LumiLightIsShadowChecking(lumiLight))
            {
                if (Physics.Raycast(
                        lightTransform.position, 
                        rayDirectionNorm, 
                        out RaycastHit hit, 
                        lightDistance, 
                        lumiLight.raycastMask))
                {
                    rayIntensity = TransparencyTest(lumiLight, hit, samplePointPos, lumiLight.raycastMask);
                    if (Mathf.Approximately(rayIntensity, 0f))
                    {
                        return LumiColor.black;
                    }
                }
            }

            float distanceSqr = Mathf.Max(rayDirectionMag.sqrMagnitude, 0.00001f);
            float rangeAttenuation = CalculateRangeAttenuation(light.range, distanceSqr, lightDistance);

            float innerCos = Mathf.Cos(Mathf.Deg2Rad * 0.5f * light.innerSpotAngle);
            float angleRangeInv = 1f / Mathf.Max(innerCos - outerCos, 0.001f);
            float spotAnglesInner = angleRangeInv;
            float spotAnglesOuter = -outerCos * angleRangeInv;
            float spotAttenuation = Mathf.Sqrt(Mathf.Clamp01(forwardDotRay * spotAnglesInner + spotAnglesOuter));
            
            float attenuation =  rangeAttenuation * spotAttenuation;

            Color color = light.color;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                color = color.linear;
            }
            
#if RP_URP || RP_HDRP
            if (QualitySettings.activeColorSpace == ColorSpace.Linear && light.useColorTemperature)
            {
                color *= Mathf.CorrelatedColorTemperatureToRGB(light.colorTemperature).linear;
            }
#endif
            
            LumiColor result = new LumiColor(color) * light.intensity * attenuation * lightDirFactor * rayIntensity;
            
            if (lumiLight.lightCookies && light.cookie != null)
            {
                LumiColor cookieIntensity = SampleSpotlightCookie(light, samplePoint);
                result *= cookieIntensity;
            }

            return result;
        }

        public LumiColor SampleLightProbes(Transform samplePoint)
        {
            Transform sampleTransform = samplePoint.transform;
            Vector3 samplePointPos = sampleTransform.position;
            LightProbes.GetInterpolatedProbe(samplePointPos, null, out harmonics);

            Color probeColor;
            if (sampleFromDirection)
            {
                harmonicsDir[0] = sampleTransform.forward;
                harmonics.Evaluate(harmonicsDir, harmonicsDirCol);
                probeColor = harmonicsDirCol[0];
                return new LumiColor(probeColor) * bakedLightIntensity;
            }

            float r = harmonics[0, 0];
            float g = harmonics[1, 0];
            float b = harmonics[2, 0];

            if (QualitySettings.activeColorSpace == ColorSpace.Gamma)
            {
                r = Mathf.LinearToGammaSpace(r);
                g = Mathf.LinearToGammaSpace(g);
                b = Mathf.LinearToGammaSpace(b);
            }
            
            LumiColor result = new LumiColor(r, g, b) * bakedLightIntensity;
            return result;
        }

        private LumiColor dLDRDecode(Color color)
        {
            LumiColor result = new LumiColor(color) * LightmapdLDRScale;
            return result;
        }
        
        static LumiColor RGBMDecode(Color color)
        {
            LumiColor result = new LumiColor(color) * color.a * LightmapRGBMScale;
            return result;
        }

        public bool SampleLightmapDirect(Renderer renderer, Texture2D lightmapTex, Vector2 lightmapUVCoord, out LumiColor sampleColor)
        {
            sampleColor = LumiColor.black;
            
            if (renderer == null || lightmapTex == null)
            {
                return false;
            }
            
            Color texColor = lightmapTex.GetPixelBilinear(lightmapUVCoord.x, lightmapUVCoord.y);

            switch (lightmapEncodingQuality)
            {
                case LightmapEncodingQuality.High:
                    if (QualitySettings.activeColorSpace == ColorSpace.Gamma) texColor = texColor.gamma;
                    sampleColor = new LumiColor(texColor);
                    break;
                case LightmapEncodingQuality.Medium:
                    if (QualitySettings.activeColorSpace == ColorSpace.Linear) texColor = texColor.linear;
                    sampleColor = RGBMDecode(texColor);
                    break;
                case LightmapEncodingQuality.Low:
#if UNITY_STANDALONE_WIN || UNITY_WEBGL
                    if (QualitySettings.activeColorSpace == ColorSpace.Linear) texColor = texColor.linear;
                    sampleColor = RGBMDecode(texColor);     
#else
                    if (QualitySettings.activeColorSpace == ColorSpace.Linear) texColor = texColor.linear;
                    sampleColor = dLDRDecode(texColor);
#endif
                    break;
            }
            
            sampleColor *= bakedLightIntensity;

            return true;
        }

        private LumiColor SampleLightmap(Transform samplePoint)
        {
            Transform sampleTransform = samplePoint.transform;
            Vector3 samplePointPos = sampleTransform.position;

            if (!Physics.Raycast(
                    samplePointPos, 
                    sampleTransform.forward, 
                    out RaycastHit hit, 
                    lightmapRayDistance, 
                    lightmapRayMask))
            {
                return LumiColor.black;
            }

            Renderer colliderRenderer = hit.collider.GetComponent<Renderer>();
            if (colliderRenderer == null)
            {
                return LumiColor.black;
            }
            
            var lightmapIndex = colliderRenderer.lightmapIndex;
            LightmapData[] lightmaps = LightmapSettings.lightmaps;
            
            if (lightmapIndex < 0 || lightmapIndex >= lightmaps.Length)
            {
                return LumiColor.black;
            }

            LightmapData lightMapInfo = lightmaps[lightmapIndex];
            if (lightMapInfo == null || lightMapInfo.lightmapColor == null)
            {
                return LumiColor.black;
            }
            
            bool success = SampleLightmapDirect(colliderRenderer, lightMapInfo.lightmapColor, hit.lightmapCoord, out LumiColor sampleColor);
            if (!success)
            {
                sampleColor = new LumiColor(lightmapFallbackColor);
            }

            return sampleColor;
        }

#if UNITY_EDITOR
        public void GetAllRealtimeSceneLights()
        {
            lights.Clear();
            var sceneLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (Light light in sceneLights)
            {
                if (light.lightmapBakeType != LightmapBakeType.Realtime &&
                    light.lightmapBakeType != LightmapBakeType.Mixed)
                {
                    continue;
                }
                
                LumiLight lumiLight = light.GetComponent<LumiLight>();
                if (lumiLight == null)
                {
                    lumiLight = light.gameObject.AddComponent<LumiLight>();
                }
                
                lights.Add(lumiLight);
            }
        }
#endif
    }
}