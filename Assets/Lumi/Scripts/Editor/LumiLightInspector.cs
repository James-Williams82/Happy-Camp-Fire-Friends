using UnityEngine;
using UnityEditor;

namespace Lumi
{
    [CustomEditor(typeof(LumiLight)), CanEditMultipleObjects]
    public class LumiLightInspector : Editor
    {
        private Texture2D customIcon;
        private LumiLight lumiLight;
        SerializedProperty activeIfLightDisabled;
        SerializedProperty shadowOcclusion;
        SerializedProperty raycastMask;
        SerializedProperty lightCookies;
        SerializedProperty transparencySupport;
        
        private void OnEnable()
        {
            lumiLight = (LumiLight)target;
            
            activeIfLightDisabled = serializedObject.FindProperty("activeIfLightDisabled");
            shadowOcclusion = serializedObject.FindProperty("shadowOcclusion");
            raycastMask = serializedObject.FindProperty("raycastMask");
            lightCookies = serializedObject.FindProperty("lightCookies");
            transparencySupport = serializedObject.FindProperty("transparencySupport");
            
            customIcon =
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Lumi/Textures/LightDetectorIcon.png");
            
            if (customIcon != null)
            {
                EditorGUIUtility.SetIconForObject(target, customIcon);
            }
        }
        
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(activeIfLightDisabled,
                new GUIContent("Active If Light Disabled",
                    "Will continue to raycast even if the associated Light component is disabled. Useful for fake lights."));
            
            EditorGUILayout.PropertyField(shadowOcclusion, new GUIContent("Shadow Occlusion", "Checks if SamplePoint is occluded (in shadow) using raycasts."));
            
            if (shadowOcclusion.enumValueIndex != 2)
            {
                EditorGUILayout.PropertyField(raycastMask, new GUIContent("Raycast Mask", "The Raycast Mask is used to determine which layers the raycast can interact with for a given light."));
            }
            
            EditorGUILayout.PropertyField(lightCookies, new GUIContent("Light Cookies", "Light cookie texture will be used when calculating light if specified in the Light component."));
            if (lightCookies.boolValue && lumiLight.Light != null && lumiLight.Light.cookie != null && !lumiLight.Light.cookie.isReadable)
            {
                EditorGUILayout.HelpBox("Light cookie texture must be read/write enabled.", MessageType.Error);
            }
            
            EditorGUILayout.PropertyField(transparencySupport,
                new GUIContent("Transparency Support",
                    "Shadow raycasts will check for cutout materials (and transparent materials in BIRP), casting through an object if appropriate."));
            if (transparencySupport.boolValue)
            {
                EditorGUILayout.HelpBox("Transparency Support can negatively impact performance.", MessageType.Warning);
            }
            
            serializedObject.ApplyModifiedProperties();
        }
    }
}