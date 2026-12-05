using UnityEngine;
using UnityEditor;
using BlazeAISpace;

[CustomEditor(typeof(PredatorBehaviour))]
[CanEditMultipleObjects]
public class PredatorBehaviourInspector : Editor
{
    #region EDITOR VARS

    string[] tabs = {"General", "Searching", "Audios", "Events"};
    int tabSelected = 0;
    int tabIndex = -1;

    PredatorBehaviour script;
    PredatorBehaviour[] scripts;

    #endregion

    #region SERIALIZED PROPERTIES
    
    SerializedProperty walkAnim,
    walkSpeed,
    runAnim,
    runSpeed,
    useSuspiciousWalk,
    suspiciousWalkAnim,
    suspiciousWalkSpeed,
    suspiciousWalkIfDistance,
    animT,
    turnSpeed,

    searchPointTime,
    searchAnims,

    avoidStopNearObstacles,
    detectionRayDistance,
    rayPosition,
    showObstacleRay,
    obstacleLayers,
    turningAroundChance,
    turningAroundSpeed,

    useAudios,
    playAudioEvery,
    audioClips,

    onSearchPointEnter,
    onSearchPointExit,
    onSuspicionEnter,
    onSuspicionExit;
    
    #endregion

    #region UNITY METHODS

    void SetScripts()
    {
        script = (PredatorBehaviour) target;

        Object[] objs = targets;
        scripts = new PredatorBehaviour[objs.Length];
        for (int i = 0; i < objs.Length; i++) {
            scripts[i] = objs[i] as PredatorBehaviour;
        }
    }

    void OnEnable()
    {
        SetScripts();
        GetLastTabSelected();

        walkAnim = serializedObject.FindProperty("walkAnim");
        walkSpeed = serializedObject.FindProperty("walkSpeed");

        runAnim = serializedObject.FindProperty("runAnim");
        runSpeed = serializedObject.FindProperty("runSpeed");
        
        useSuspiciousWalk = serializedObject.FindProperty("useSuspiciousWalk");
        suspiciousWalkAnim = serializedObject.FindProperty("suspiciousWalkAnim");
        suspiciousWalkSpeed = serializedObject.FindProperty("suspiciousWalkSpeed");
        suspiciousWalkIfDistance = serializedObject.FindProperty("suspiciousWalkIfDistance");

        animT = serializedObject.FindProperty("animT");
        turnSpeed = serializedObject.FindProperty("turnSpeed");

        searchPointTime = serializedObject.FindProperty("searchPointTime");
        searchAnims = serializedObject.FindProperty("searchAnims");

        avoidStopNearObstacles = serializedObject.FindProperty("avoidStopNearObstacles");
        detectionRayDistance = serializedObject.FindProperty("detectionRayDistance");
        rayPosition = serializedObject.FindProperty("rayPosition");
        showObstacleRay = serializedObject.FindProperty("showObstacleRay");
        obstacleLayers = serializedObject.FindProperty("obstacleLayers");
        turningAroundChance = serializedObject.FindProperty("turningAroundChance");
        turningAroundSpeed = serializedObject.FindProperty("turningAroundSpeed");

        useAudios = serializedObject.FindProperty("useAudios");
        playAudioEvery = serializedObject.FindProperty("playAudioEvery");
        audioClips = serializedObject.FindProperty("audioClips");

        onSearchPointEnter = serializedObject.FindProperty("onSearchPointEnter");
        onSearchPointExit = serializedObject.FindProperty("onSearchPointExit");
        onSuspicionEnter = serializedObject.FindProperty("onSuspicionEnter");
        onSuspicionExit = serializedObject.FindProperty("onSuspicionExit");
    }

    public override void OnInspectorGUI ()
    {
        StyleToolbar();
        BlazeAIEditor.RefreshAnimationStateNames(script.blaze.anim);
        EditorGUILayout.LabelField("Hover on any property below for insights", EditorStyles.helpBox);
        EditorGUILayout.Space(10);

        tabIndex = -1;

        switch (tabSelected)
        {
            case 0:
                DrawGeneralTab(script);
                break;
            case 1:
                DrawSearchingTab(script);
                break;
            case 2:
                DrawAudiosTab(script);
                break;
            case 3:
                DrawEventsTab(script);
                break;
        }

        EditorPrefs.SetInt("BlazePBTabSelected", tabSelected);
        serializedObject.ApplyModifiedProperties();
    }

    #endregion

    #region DRAWING INSPECTOR

    void StyleToolbar()
    {
        GUILayout.BeginHorizontal();
        
        foreach (string item in tabs) 
        {
            tabIndex++;

            if (tabIndex == tabSelected) {
                // selected button
                GUILayout.Button(item, BlazeAIEditor.ToolbarStyling(true), GUILayout.MinWidth(80), GUILayout.Height(35));
            }
            else {
                // unselected buttons
                if (GUILayout.Button(item, BlazeAIEditor.ToolbarStyling(false), GUILayout.MinWidth(80), GUILayout.Height(35))) {
                    // this will get set when button is pressed
                    tabSelected = tabIndex;
                }
            }
        }

        GUILayout.EndHorizontal();
    }

    void DrawGeneralTab(PredatorBehaviour script)
    {
        bool isLinked = script.IsLinkedToBlaze();        

        EditorGUILayout.BeginHorizontal(StatusBoxStyle());
        GUILayout.Box("Blaze Status:", StatusLabelStyle());

        if (isLinked) GUILayout.Label("Linked", LinkedTextStyle(isLinked));
        else GUILayout.Label("Not Linked", LinkedTextStyle(isLinked));

        if (GUILayout.Button("Link", LinkBtnStyle())) {
            script.LinkToBlaze();
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Walking", EditorStyles.boldLabel);
            BlazeAIEditor.DrawPopupProperty(script.blaze.anim, "Walk Anim", "walkAnim", ref script.walkAnim, scripts);
            EditorGUILayout.PropertyField(walkSpeed);
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Running", EditorStyles.boldLabel);
            BlazeAIEditor.DrawPopupProperty(script.blaze.anim, "Run Anim", "runAnim", ref script.runAnim, scripts);
            EditorGUILayout.PropertyField(runSpeed);
        GUILayout.EndVertical();
        
        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Suspicious Walk", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(useSuspiciousWalk);
            if (script.useSuspiciousWalk) {
                BlazeAIEditor.DrawPopupProperty(script.blaze.anim, "Suspicious Walk Anim", "suspiciousWalkAnim", ref script.suspiciousWalkAnim, scripts);
                EditorGUILayout.PropertyField(suspiciousWalkSpeed);
                EditorGUILayout.PropertyField(suspiciousWalkIfDistance);
            }
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Anim T and Turning Speed", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(animT);
            EditorGUILayout.PropertyField(turnSpeed);
        GUILayout.EndVertical();
    }

    void DrawSearchingTab(PredatorBehaviour script)
    {
        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Search Points", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(searchPointTime);
        GUILayout.EndVertical();
        BlazeAIEditor.DrawArrayWithStyle(searchAnims, "Search Animations", true);

        EditorGUILayout.Space();
        
        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Avoid Stopping Close To Obstacles", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(avoidStopNearObstacles);
            if (script.avoidStopNearObstacles) 
            {
                EditorGUILayout.Space();
                EditorGUILayout.PropertyField(detectionRayDistance);
                EditorGUILayout.PropertyField(rayPosition);
                EditorGUILayout.PropertyField(showObstacleRay);
                EditorGUILayout.PropertyField(obstacleLayers);
                EditorGUILayout.Space(10);

                EditorGUILayout.LabelField("Turn AI around if stops close to obstacle. Set turning animations in Blaze (general tab > waypoints sub-tab > turning section)", BoxStyle());
                EditorGUILayout.PropertyField(turningAroundChance);
                EditorGUILayout.PropertyField(turningAroundSpeed);
            }
        GUILayout.EndVertical();
    }

    void DrawAudiosTab(PredatorBehaviour script)
    {
        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Audios In Searching", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(useAudios);
            if (script.useAudios) {
                EditorGUILayout.PropertyField(playAudioEvery);
                GUILayout.EndVertical();
                BlazeAIEditor.DrawArrayWithStyle(audioClips, "Set Audio Clips");
                return;
            }
        GUILayout.EndVertical();
    }

    void DrawEventsTab(PredatorBehaviour script)
    {
        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Search Point Events", BoxStyle());
            EditorGUILayout.PropertyField(onSearchPointEnter);
            EditorGUILayout.PropertyField(onSearchPointExit);
        GUILayout.EndVertical();

        EditorGUILayout.Space();
        
        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            if (!script.useSuspiciousWalk) {
                EditorGUILayout.LabelField("Locked - [Use Suspicious Walk] is disabled in general tab", BoxStyle());
            }
            else {
                EditorGUILayout.LabelField("On Suspicious Events", BoxStyle());
            }

            EditorGUI.BeginDisabledGroup(!script.useSuspiciousWalk);
                EditorGUILayout.PropertyField(onSuspicionEnter);
                EditorGUILayout.PropertyField(onSuspicionExit);
            EditorGUI.EndDisabledGroup();
        GUILayout.EndVertical();
    }

    #endregion

    #region MISC

    void GetLastTabSelected()
    {
        if (EditorPrefs.HasKey("BlazePBTabSelected")) {
            tabSelected = EditorPrefs.GetInt("BlazePBTabSelected");
            return;
        }
        
        tabSelected = 0;
    }

    #endregion

    #region STYLING

    GUIStyle BoxStyle()
    {
        var boxStyle = new GUIStyle();
        boxStyle.fontSize = 12;
        boxStyle.margin = new RectOffset(0,0,0,0);
        boxStyle.padding = new RectOffset(5,5,5,5);
        boxStyle.normal.background = BlazeAIEditor.MakeTex(1, 1, new Color(0.15f, 0.15f, 0.15f));
        boxStyle.normal.textColor = new Color(0.85f, 0.5f, 0);
        boxStyle.wordWrap = true;

        return boxStyle;
    }

    GUIStyle StatusBoxStyle()
    {
        var boxStyle = new GUIStyle();
        boxStyle.margin = new RectOffset(0,0,0,0);
        boxStyle.padding = new RectOffset(5,5,5,5);
        boxStyle.normal.background = BlazeAIEditor.MakeTex(1, 1, new Color(0.15f, 0.15f, 0.15f));
        return boxStyle;
    }

    GUIStyle StatusLabelStyle()
    {
        var textStyle = new GUIStyle(GUI.skin.box);
        textStyle.margin = new RectOffset(0,0,8,0);
        textStyle.normal.textColor = Color.white;
        return textStyle;
    }

    GUIStyle LinkedTextStyle(bool isLinked)
    {
        var textStyle = new GUIStyle();
        textStyle.fontSize = 16;
        textStyle.margin = new RectOffset(0,0,8,0);
        textStyle.alignment = TextAnchor.MiddleCenter;

        if (isLinked) {
            textStyle.normal.textColor = new Color(0, 0.6f, 0.15f);
            return textStyle;
        }
        
        textStyle.normal.textColor = new Color(0.7f, 0, 0.15f);
        textStyle.active.textColor = new Color(0.5f, 0, 0.1f);
        return textStyle;
    }

    GUIStyle LinkBtnStyle()
    {
        var btnStyle = new GUIStyle();
        btnStyle.fontSize = 15;
        btnStyle.margin = new RectOffset(0,0,0,0);
        btnStyle.padding = new RectOffset(4,4,4,4);
        btnStyle.alignment = TextAnchor.MiddleCenter;
        btnStyle.normal.textColor = new Color(1, 1, 1);
        btnStyle.active.textColor = new Color(0.7f, 0.7f, 0.7f);
        btnStyle.normal.background = BlazeAIEditor.MakeTex(1, 1, new Color(0, 0.4f, 0.15f));
        btnStyle.active.background = BlazeAIEditor.MakeTex(1, 1, new Color(0, 0.3f, 0.1f));
        return btnStyle;
    }

    #endregion
}