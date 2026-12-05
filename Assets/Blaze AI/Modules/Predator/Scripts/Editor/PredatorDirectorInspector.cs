using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PredatorDirector))]
public class PredatorDirectorInspector : Editor
{
    #region EDITOR VARS

    string[] tabs = {"General", "Enter/Exit", "Searching", "Events"};
    int tabSelected = 0;
    int tabIndex = -1;
    PredatorDirector script;

    #endregion

    #region SERIALIZED PROPERTIES

    SerializedProperty prey,
    callPredatorByTimer,
    predatorCallTime,
    amountOfSearchPoints,
    preyLocationApproximation,
    showLocationApproximation,
    alwaysUpdatePreyArea,
    minAndMaxLevelDiff,

    useClosingIn,
    closingInMinRadius,

    entryAndExitPoints,
    showPoints,

    spawnOnStart,
    neverExit,

    resetSearchOnDistract,

    exitIfPreyTooFar,
    exitOnDistance,

    noiseMaximum,
    dropNoiseOverTime,
    dropNoisePointEvery,

    showWarnings,

    onPredatorEnter,
    onPredatorExit;

    #endregion

    #region UNITY METHODS

    void OnEnable()
    {
        GetLastTabSelected();

        prey = serializedObject.FindProperty("prey");
        callPredatorByTimer = serializedObject.FindProperty("callPredatorByTimer");
        predatorCallTime = serializedObject.FindProperty("predatorCallTime");
        spawnOnStart = serializedObject.FindProperty("spawnOnStart");
        neverExit = serializedObject.FindProperty("neverExit");
        entryAndExitPoints = serializedObject.FindProperty("entryAndExitPoints");
        showPoints = serializedObject.FindProperty("showPoints");
        exitIfPreyTooFar = serializedObject.FindProperty("exitIfPreyTooFar");
        exitOnDistance = serializedObject.FindProperty("exitOnDistance");
        showWarnings = serializedObject.FindProperty("showWarnings");
        amountOfSearchPoints = serializedObject.FindProperty("amountOfSearchPoints");
        preyLocationApproximation = serializedObject.FindProperty("preyLocationApproximation");
        showLocationApproximation = serializedObject.FindProperty("showLocationApproximation");
        alwaysUpdatePreyArea = serializedObject.FindProperty("alwaysUpdatePreyArea");
        useClosingIn = serializedObject.FindProperty("useClosingIn");
        closingInMinRadius = serializedObject.FindProperty("closingInMinRadius");
        resetSearchOnDistract = serializedObject.FindProperty("resetSearchOnDistract");
        onPredatorEnter = serializedObject.FindProperty("onPredatorEnter");
        onPredatorExit = serializedObject.FindProperty("onPredatorExit");
        minAndMaxLevelDiff = serializedObject.FindProperty("minAndMaxLevelDiff");
        noiseMaximum = serializedObject.FindProperty("noiseMaximum");
        dropNoiseOverTime = serializedObject.FindProperty("dropNoiseOverTime");
        dropNoisePointEvery = serializedObject.FindProperty("dropNoisePointEvery");
    }

    protected virtual void OnSceneGUI()
    {
        DrawPointHandles();
    }

    public override void OnInspectorGUI ()
    {
        StyleToolbar();
        EditorGUILayout.LabelField("Hover on any property below for insights", EditorStyles.helpBox);
        EditorGUILayout.Space(10);

        script = (PredatorDirector) target;
        tabIndex = -1;
        
        PropertyWarnings();

        switch (tabSelected)
        {
            case 0:
                DrawGeneralTab(script);
                break;
            case 1:
                DrawEntryAndExitTab(script);
                break;
            case 2:
                DrawSearchingTab(script);
                break;
            case 3:
                DrawEventsTab();
                break;
        }

        EditorPrefs.SetInt("BlazePDTabSelected", tabSelected);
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

    void DrawGeneralTab(PredatorDirector script)
    {
        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Set Target", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(prey);
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Calling Predator", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(callPredatorByTimer);
            if (script.callPredatorByTimer) {
                EditorGUILayout.PropertyField(predatorCallTime);
            }
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Spawn and Exit", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(spawnOnStart);
            EditorGUILayout.PropertyField(neverExit);
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Noise Meter", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(noiseMaximum);
            EditorGUILayout.PropertyField(dropNoiseOverTime);
            if (script.dropNoiseOverTime) {
                EditorGUILayout.PropertyField(dropNoisePointEvery);
            }
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Warnings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(showWarnings);
        GUILayout.EndVertical();
    }

    void DrawEntryAndExitTab(PredatorDirector script)
    {
        if (script.spawnOnStart && script.neverExit) {
            EditorGUILayout.LabelField("Locked ([Spawn On Start] and [Never Exit] are both enabled)", BlazeAIEditor.BoxStyle());
        }
        EditorGUI.BeginDisabledGroup(script.spawnOnStart && script.neverExit);
            BlazeAIEditor.DrawArrayWithStyle(entryAndExitPoints, "Locations for AI Enter and Exit", true);
        EditorGUI.EndDisabledGroup();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.PropertyField(showPoints);
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Auto Exit On Distance", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(exitIfPreyTooFar);
            if (script.exitIfPreyTooFar) {
                EditorGUILayout.PropertyField(exitOnDistance);
            }
        GUILayout.EndVertical();
    }

    void DrawSearchingTab(PredatorDirector script)
    {
        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Search Points", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(amountOfSearchPoints);
            EditorGUILayout.Space();

            GUI.SetNextControlName("preyLocationApproximation");
            EditorGUILayout.PropertyField(preyLocationApproximation);
            if (script.prey == null) {
                EditorGUILayout.LabelField("Nothing will be shown - Prey is empty and must be set", EditorStyles.helpBox);
            }
            EditorGUI.BeginDisabledGroup(script.prey == null);
                EditorGUILayout.PropertyField(showLocationApproximation);
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(alwaysUpdatePreyArea);
            EditorGUILayout.PropertyField(minAndMaxLevelDiff);
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Close On Prey Location", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(useClosingIn);
            if (script.useClosingIn) {
                EditorGUILayout.PropertyField(closingInMinRadius);
            }
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.LabelField("Reset Search If Distracted", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(resetSearchOnDistract);
        GUILayout.EndVertical();
    }

    void DrawEventsTab()
    {
        GUILayout.BeginVertical(BlazeAIEditor.BlockStyle());
            EditorGUILayout.PropertyField(onPredatorEnter);
            EditorGUILayout.PropertyField(onPredatorExit);
        GUILayout.EndVertical();
    }

    #endregion

    #region MISC
    
    void GetLastTabSelected()
    {
        if (EditorPrefs.HasKey("BlazePDTabSelected")) {
            tabSelected = EditorPrefs.GetInt("BlazePDTabSelected");
            return;
        }
        
        tabSelected = 0;
    }

    void DrawPointHandles()
    {
        if (script == null) {
            return;
        }
        
        if (!script.showPoints) {
            return;
        }

        if (script.entryAndExitPoints == null) {
            return;
        }

        int max = script.entryAndExitPoints.Length;
        for (int i=0; i<max; i++) {
            EditorGUI.BeginChangeCheck();
            Vector3 currentPoint = script.entryAndExitPoints[i].location;
            Vector3 newTargetPosition = Handles.PositionHandle(currentPoint, Quaternion.identity);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(script, "Change entry/exit point");
                script.entryAndExitPoints[i].location = newTargetPosition;
            }
        }
    }

    void PropertyWarnings()
    {
        if (script == null) {
            return;
        }

        // only run when property is out of focus (not being edited)
        if (GUI.GetNameOfFocusedControl() == "preyLocationApproximation") {
            return;
        }

        if (script.closingInMinRadius > script.preyLocationApproximation) {
            if (UnityEditor.EditorUtility.DisplayDialog("[Closing In Min Radius] value is too large",
                $"[Closing In Min Radius] can't be bigger than [Prey Location Approximation]. Please use a value less than {script.preyLocationApproximation}. It's been automatically adjusted.", "Ok")) {
            }

            script.closingInMinRadius = script.preyLocationApproximation - 2;
            return;
        }
    }

    #endregion
}