using UnityEngine;
using UnityEditor;

namespace Lumi
{
    [CustomEditor(typeof(LightDetector)), CanEditMultipleObjects]
    public class LightDetectorInspector : Editor
    {
        private Texture2D customIcon;

        private LightDetector lightDetector;
        
        SerializedProperty samplePoints;
        SerializedProperty lights;
        
        SerializedProperty realtimeLightSampling;
        SerializedProperty bakedLightSampling;
        SerializedProperty lightmapRayMask;
        SerializedProperty lightmapRayDistance;
        SerializedProperty sampleFromDirection;
        
        SerializedProperty perceivedBrightness;
        SerializedProperty lightSampleEvaluationMode;
        SerializedProperty lightmapEncodingQuality;
        SerializedProperty lightmapFallbackColor;
        SerializedProperty transparencyMaxRays;
        SerializedProperty bakedLightIntensity;
        
        SerializedProperty outputMode;
        SerializedProperty whitePoint;
        
        SerializedProperty normalizeOutput;
        SerializedProperty remapFromRange;
        
        SerializedProperty adjustmentMode;
        SerializedProperty postAdjustmentPow;
        SerializedProperty postAdjustmentCurve;
        
        SerializedProperty runInEditor;
        SerializedProperty drawSamplePointGizmos;
        SerializedProperty samplePointGizmoSize;

        private void OnEnable()
        {
            lightDetector = (LightDetector)target;

            samplePoints = serializedObject.FindProperty("samplePoints");
            lights = serializedObject.FindProperty("lights");
            
            realtimeLightSampling = serializedObject.FindProperty("realtimeLightSampling");
            bakedLightSampling = serializedObject.FindProperty("bakedLightSampling");
            lightmapRayMask = serializedObject.FindProperty("lightmapRayMask");
            lightmapRayDistance = serializedObject.FindProperty("lightmapRayDistance");
            sampleFromDirection = serializedObject.FindProperty("sampleFromDirection");
            
            perceivedBrightness = serializedObject.FindProperty("perceivedBrightness");
            lightSampleEvaluationMode = serializedObject.FindProperty("lightSampleEvaluationMode");
            lightmapEncodingQuality = serializedObject.FindProperty("lightmapEncodingQuality");
            lightmapFallbackColor = serializedObject.FindProperty("lightmapFallbackColor");
            transparencyMaxRays = serializedObject.FindProperty("transparencyMaxRays");
            bakedLightIntensity = serializedObject.FindProperty("bakedLightIntensity");
            
            outputMode = serializedObject.FindProperty("outputMode");
            whitePoint = serializedObject.FindProperty("whitePoint");
            
            normalizeOutput = serializedObject.FindProperty("normalizeOutput");
            remapFromRange = serializedObject.FindProperty("remapFromRange");
            
            adjustmentMode = serializedObject.FindProperty("adjustmentMode");
            postAdjustmentPow = serializedObject.FindProperty("postAdjustmentPow");
            postAdjustmentCurve = serializedObject.FindProperty("postAdjustmentCurve");
            
            runInEditor = serializedObject.FindProperty("runInEditor");
            drawSamplePointGizmos = serializedObject.FindProperty("drawSamplePointGizmos");
            samplePointGizmoSize = serializedObject.FindProperty("samplePointGizmoSize");

            EditorApplication.update += OnEditorUpdate;

            customIcon =
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Lumi/Textures/LightDetectorIcon.png");
            
            if (customIcon != null)
            {
                EditorGUIUtility.SetIconForObject(target, customIcon);
            }
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
        }

        private void OnEditorUpdate()
        {
            if (lightDetector.runInEditor || Application.isPlaying)
            {
                Repaint();
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(samplePoints, new GUIContent("Sample Points"), true);
            EditorGUILayout.PropertyField(lights, new GUIContent("Lights"), true);

            if (GUILayout.Button("Get All Realtime Scene Lights"))
            {
                lightDetector.GetAllRealtimeSceneLights();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
            
            EditorGUILayout.PropertyField(perceivedBrightness,
                new GUIContent("Perceived Brightness",
                    "Sampled light amount is adjusted based on colour - a green light will produce a higher intensity than a blue light at the same sample point."));
            
            EditorGUILayout.PropertyField(lightSampleEvaluationMode,
                new GUIContent("Light Sample Evaluation Mode",
                    "Average - averages the intensity of all sample points.\nMax - picks the highest intensity of all sample points."));

            if (bakedLightSampling.enumValueIndex == (int)LightDetector.BakedLightMode.None && realtimeLightSampling.boolValue == false)
            {
                EditorGUILayout.HelpBox(
                    "Light Detector is not set to sample any light.",
                    MessageType.Warning);
            }
            
            EditorGUILayout.PropertyField(sampleFromDirection, new GUIContent("Sample From Direction"), true);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Realtime Lights", EditorStyles.boldLabel);
            
            EditorGUILayout.PropertyField(realtimeLightSampling, new GUIContent("Realtime Light Sampling"), true);
            
            EditorGUILayout.PropertyField(transparencyMaxRays,
                new GUIContent("Transparency Max Rays", "When a light is set up to support transparent shaders, this property controls the maximum number of rays that can be used to penetrate transparent materials."));
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Baked Lights", EditorStyles.boldLabel);
            
            EditorGUILayout.PropertyField(bakedLightSampling,
                new GUIContent("Baked Light Sampling",
                    "None - Baked lighting will not be sampled.\nLight Probes - Baked lighting will be sampled from Light Probes.\nLightmap - Baked lighting will be sampled from a lightmap forward of a sample point."));
            
            EditorGUILayout.PropertyField(bakedLightIntensity, new GUIContent("Baked Light Intensity"));

            if (bakedLightSampling.enumValueIndex == (int)LightDetector.BakedLightMode.Lightmap)
            {
                EditorGUILayout.PropertyField(lightmapEncodingQuality,
                    new GUIContent("Lightmap Encoding Quality", "Setting MUST match Project Settings > Player Settings > Lightmap Encoding if lightmap sampling is used."));
                
                EditorGUILayout.PropertyField(lightmapRayMask, new GUIContent("Lightmap Ray Mask"), true);
                EditorGUILayout.PropertyField(lightmapRayDistance, new GUIContent("Lightmap Ray Distance"), true);
            
                EditorGUILayout.PropertyField(lightmapFallbackColor,
                    new GUIContent("Lightmap Fallback Color", "This color is used if lightmap sampling fails."));
            }
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);
            
            EditorGUILayout.PropertyField(outputMode, new GUIContent("Output Mode"));
            
            if (outputMode.enumValueIndex == 1)
            {
                EditorGUILayout.PropertyField(whitePoint, new GUIContent("White Point"));
            }
            else
            {
                EditorGUILayout.PropertyField(normalizeOutput, new GUIContent("Normalize Output"));

                if (normalizeOutput.boolValue)
                {
                    EditorGUILayout.PropertyField(remapFromRange, new GUIContent("Remap From Range"));
                }
            }
            
            EditorGUILayout.PropertyField(adjustmentMode, new GUIContent("Adjustment Mode"));
            if (adjustmentMode.enumValueIndex == 1)
            {
                EditorGUILayout.PropertyField(postAdjustmentPow, new GUIContent("Power"));
            }
            else if (adjustmentMode.enumValueIndex == 2)
            {
                EditorGUILayout.PropertyField(postAdjustmentCurve, new GUIContent("Curve"));
            }
            
            if (lightDetector.runInEditor || Application.isPlaying)
            {
                EditorGUILayout.Space();

                string label = (outputMode.enumValueIndex == 0) ? "Luminance" : "Lightness";
                
                EditorGUILayout.LabelField(label, lightDetector.Output.ToString("F2"));
                EditorGUILayout.ColorField("Output Color", lightDetector.FinalColor);
            }
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(runInEditor, new GUIContent("Run in Editor"));
            EditorGUILayout.PropertyField(drawSamplePointGizmos, new GUIContent("Draw Sample Point Gizmos"));

            if (drawSamplePointGizmos.boolValue)
            {
                EditorGUILayout.PropertyField(samplePointGizmoSize, new GUIContent("Sample Point Gizmo Size"));
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}