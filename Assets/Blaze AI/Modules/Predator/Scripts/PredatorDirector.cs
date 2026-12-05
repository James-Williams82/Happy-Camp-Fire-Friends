using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;
using BlazeAISpace;

[AddComponentMenu("Blaze AI/Modules/Predator/Predator Director")]
public class PredatorDirector : MonoBehaviour
{
    #region PROPERTIES

    [Tooltip("Set the target you want to hunt down here.")]
    public GameObject prey;

    [Tooltip("If set to true, predator will be automatically called by a timer that you set min and max values to. You will also be able to call predator via API - EnterPredator() - If false, predator will wait for the API call only and no timer will be placed.")]
    public bool callPredatorByTimer = true;
    [Min(0)] public Vector2 predatorCallTime = new Vector2(500, 800);
    [Tooltip("Number of search points to try to find the prey. A random value will be generated between the two values. For a constant value set the two fields to the same number.")]
    [Min(1)] public Vector2 amountOfSearchPoints = new Vector2(3, 6);

    [Min(0), Tooltip("This is used when the director sends the predator AI to hunt the target. It gives the AI the approximate location (area) of the prey. The closer this value is to zero the more precise the prey location is but TAKE NOTE: the more precise you make it for the AI, the less fair it is for the player. A value in the middle would be best.")]
    public float preyLocationApproximation = 15;
    [Tooltip("Will show the location approximation radius on the prey in scene view. Prey must be set first.")]
    public bool showLocationApproximation = true;
    [Tooltip("If enabled, the director will always update the AI with the approximate prey area even if they change locations. If disabled, the director will update the AI only once on entry.")]
    public bool alwaysUpdatePreyArea = true;
    [Tooltip("To avoid the location approximation getting a point that is on a different floor (higher or lower) than the prey, here you can set the min and max difference. By default you should leave this alone unless you're getting unexpected behaviour due to level design. X is for minimum and Y for maximum. HOW IT WORKS: the generated location will check the difference between it's Y axis and the prey's Y axis and this diff. shouldn't be smaller than X (of this property) and shouldn't be bigger than Y (than this property).")]
    public Vector2 minAndMaxLevelDiff = new Vector2(-0.5f, 0.5f);
    
    [Tooltip("On each search point the radius will decrease gradually to close in on the prey. On finishing last point the radius will reset again and the cycle continues. How it works: If [PreyLocationApproximation] is 15 and 3 search points are generated then 15 / 3 = 5. So on each search point the radius will decrease by 5 closing in on the prey.")]
    public bool useClosingIn;
    [Tooltip("To avoid the approximation radius becoming too small from the closing in, which may give away exactly where the prey is located, making it unfair to the player. You can set here the minimum radius allowed to give the player a chance.")]
    public float closingInMinRadius = 5;

    public EntryAndExitPoint[] entryAndExitPoints;
    [Tooltip("Shows the entry and exit points in the scene view.")]
    public bool showPoints = true;
    
    [Tooltip("Let the AI be spawned on start.")]
    public bool spawnOnStart; 
    
    [Tooltip("AI will search indefintely and never exit.")]
    public bool neverExit;

    [Tooltip("If AI gets distracted, it'll restart it's search.")]
    public bool resetSearchOnDistract;

    [Tooltip("If true, the AI will automatically exit if the distance to prey exceeds the value. If false, the AI will never exit until it finishes it's searching.")]
    public bool exitIfPreyTooFar;
    [Min(0), Tooltip("The distance to prey which if exceeded the AI will automatically exit.")]
    public float exitOnDistance = 30;

    [Range(0, 100), Tooltip("Add noise using API - AddNoise(points) - when the added value of points reaches this maximum the predator will automatically be called to enter.")]
    public int noiseMaximum = 50;
    [Tooltip("If enabled, the noise meter will drop over time. If disabled, the noise meter will be fixed and only resets after it reaches the maximum set value.")]
    public bool dropNoiseOverTime = false;
    [Min(0), Tooltip("Set the amount of seconds it takes to drop one point from the noise meter.")]
    public float dropNoisePointEvery = 5;

    public bool showWarnings = true;

    public UnityEvent onPredatorEnter;
    public UnityEvent onPredatorExit;

    #endregion

    #region SYSTEM VARS

    public static PredatorDirector instance;
    [HideInInspector] public PredatorBehaviour predatorAI { private set; get; }
    public State state = State.Wait;
    public Vector3 endPoint {
        get {
            return approxPreyLocation;
        }
    }
    public float predatorDistanceToPrey { private set; get; }
    public float timeUntilEnter { 
        get { 
            return chosenCallTime - _callTimer; 
        }
    }
    public int searchPointsDone {private set; get; }
    public bool isForcedExit {private set; get; }
    public int noiseMeter { private set; get; }

    protected Vector3 approxPreyLocation;
    protected float chosenCallTime;
    protected float _callTimer = 0;
    protected float _dropNoiseTimer = 0;

    protected int chosenSearchPointsAmount = 1;
    protected int chosenLocIndex = 0;

    protected Vector3[] generatedSearchPoints = new Vector3[10];
    protected Vector3 lastPreyLocation;

    protected bool isExited = true;
    protected bool sawEnemyOnce = false;

    
    public enum State 
    {
        Wait,
        Hunt,
        Exit
    }

    [System.Serializable]
    public struct EntryAndExitPoint
    {
        public Vector3 location;
        public bool entryPoint;
        public bool exitPoint;
    }

    #endregion

    #region UNITY METHODS

    void Awake()
    {
        if (PredatorDirector.instance == null) {
            PredatorDirector.instance = this;
        }
        else {
            Destroy(this);
        }

        ValidatePropsOnStart();
        SetCallTime();
        
        if (spawnOnStart) {
            StartCoroutine("SpawnOnStart");
        }
        else {
            StartCoroutine("DisableOnStart");
        }
    }

    void Update()
    {
        CheckStates();
        SetDistance();
    }

    #endregion

    #region METHODS

    protected virtual IEnumerator DisableOnStart()
    {
        yield return new WaitForSeconds(0);

        if (predatorAI == null) {
            yield break;
        }

        if (preyLocationApproximation < predatorAI.blaze.navmeshAgent.height) {
            preyLocationApproximation = predatorAI.blaze.navmeshAgent.height + 1;
        }
        
        predatorAI.gameObject.SetActive(false);
    }

    protected virtual IEnumerator SpawnOnStart()
    {
        yield return new WaitForSeconds(0);
        
        if (preyLocationApproximation < predatorAI.blaze.navmeshAgent.height) {
            preyLocationApproximation = predatorAI.blaze.navmeshAgent.height + 1;
        }

        SetCallTime();
        SetSearchPointsAmount();
        state = State.Hunt;
        predatorAI.SetState(PredatorBehaviour.State.Searching);
    }

    void ValidatePropsOnStart()
    {
        if (closingInMinRadius > preyLocationApproximation) {
            closingInMinRadius = preyLocationApproximation - 2;
        }
    }

    // run the method for each state
    void CheckStates()
    {
        switch (state) 
        {
            case State.Wait:
                CallTimer();
                DropNoise();
                break;
            case State.Hunt:
                WatchAI();
                break;
            case State.Exit:
                WatchAI();
                break;
        }
    }

    protected virtual void WatchAI()
    {
        if (predatorAI == null) {
            return;
        }

        if (predatorAI.blaze == null) {
            return;
        }

        if (isForcedExit) {
            if (predatorAI.blaze.state != BlazeAI.State.normal 
            && predatorAI.blaze.state != BlazeAI.State.alert 
            && predatorAI.blaze.state != BlazeAI.State.hit) {
                predatorAI.blaze.SetState(BlazeAI.State.normal);
                predatorAI.blaze.friendly = true;
            }

            return;
        }

        if (predatorAI.blaze.state == BlazeAI.State.attack) {
            ResetHunt();
            return;
        }

        if (resetSearchOnDistract && predatorAI.blaze.state == BlazeAI.State.distracted) {
            ResetHunt();
            return;
        }

        if (predatorAI.blaze.state != BlazeAI.State.normal
        && predatorAI.blaze.state != BlazeAI.State.alert 
        && predatorAI.blaze.state != BlazeAI.State.distracted) {
            ResetHunt();
        }
    }

    protected virtual void ResetHunt()
    {
        if (predatorAI == null) {
            return;
        }
        
        state = State.Hunt;
        predatorAI.SetState(PredatorBehaviour.State.Searching);
        ResetFinishedSearchPoints();
        sawEnemyOnce = true;
        
        if (predatorAI.blaze.enemyToAttack != null) {
            lastPreyLocation = predatorAI.blaze.enemyToAttack.transform.position;
            return;
        }
        
        lastPreyLocation = predatorAI.transform.position;
    }

    protected virtual void SpawnPredator(int entryPointIndex)
    {
        if (entryPointIndex == -1) {
            return;
        }

        SetCallTime();
        SetSearchPointsAmount();

        onPredatorEnter.Invoke();
        predatorAI.Enter(entryAndExitPoints[entryPointIndex].location);

        isExited = false;
        state = State.Hunt;
    }

    protected virtual void FromExitToHunt()
    {
        SetCallTime();
        SetSearchPointsAmount();
        predatorAI.Rehunt();
        isExited = false;
        isForcedExit = false;
        predatorAI.blaze.friendly = false;
        state = State.Hunt;
    }

    protected virtual void InstructToExit(int exitPointIndex)
    {
        if (predatorAI == null || chosenLocIndex == -1) {
            return;
        }

        state = State.Exit;
        ResetFinishedSearchPoints();
        chosenLocIndex = exitPointIndex;
        predatorAI.Exit(entryAndExitPoints[exitPointIndex].location);
    }

    protected virtual void SetDistance()
    {
        if (predatorAI == null || prey == null) {
            return;
        }

        // check distance using path corners
        predatorDistanceToPrey = Vector3.Distance(predatorAI.transform.position, prey.transform.position);

        
        // starting from here check if AI is to exit if distance too far from prey

        if (state != State.Hunt) {
            return;
        }

        // we need to run this only after the AI has done one search point
        // to avoid this check from running on AI enter
        if (searchPointsDone < 1 && !isExited) {
            return;
        }

        if (!exitIfPreyTooFar) {
            return;
        }

        // check distance using vector3
        float tempDistance = Vector3.Distance(prey.transform.position, predatorAI.transform.position);
        if (tempDistance >= exitOnDistance) {
            ExitPredator();
        }
    }

    // location approximation will be handled by the method, just pass the location
    // the result will be in approxPreyLocation variable
    protected virtual Vector3 GetApproxPreyArea(Vector3 location)
    {
        if (predatorAI == null) {
            ShowWarning("Operation Skipped: GetApproxPreyArea() can't trigger because there is no predator AI found.");
            return Vector3.zero;
        }

        if (predatorAI.blaze == null) {
            ShowWarning("Operation Skipped: GetApproxPreyArea() can't trigger because the predator doesn't have a Blaze AI component.");
            return Vector3.zero;
        }

        location = predatorAI.blaze.ValidateYPoint(location);

        float radius = preyLocationApproximation;
        float agentHeight = predatorAI.blaze.navmeshAgent.height * 2;
        float minRadius;

        // set the minimum radius -> to avoid the AI doing very small walks
        if (preyLocationApproximation > agentHeight) {
            minRadius = agentHeight;
        }
        else {
            if (useClosingIn) {
                minRadius = closingInMinRadius - predatorAI.blaze.navmeshAgent.height;
            }

            minRadius = preyLocationApproximation - 2;
        }

        // set the max radius for closing in
        if (useClosingIn) {
            float closeInBy = preyLocationApproximation / chosenSearchPointsAmount;
            radius = Mathf.Clamp(preyLocationApproximation - (searchPointsDone * closeInBy), closingInMinRadius, preyLocationApproximation);
        }

        // generate 10 random search points
        Vector3 tempLoc;
        for (int i=0; i<10; i++) {
            tempLoc = predatorAI.blaze.RandomSpherePoint(location, radius, false);
            
            // location shouldn't be too big or small
            if (predatorAI.blaze.CalculateCornersDistanceFrom(location, tempLoc) > radius
            || predatorAI.blaze.CalculateCornersDistanceFrom(predatorAI.transform.position, tempLoc) < minRadius
            || !predatorAI.blaze.IsPathReachable(tempLoc)) {
                generatedSearchPoints[i] = Vector3.zero;
                continue;
            }
            
            // avoid selecting positions that are on a higher or lower floor
            float heightProjection = Mathf.Abs(tempLoc.y) - Mathf.Abs(location.y);
            if (heightProjection != 0 && (heightProjection < minAndMaxLevelDiff.x || heightProjection > minAndMaxLevelDiff.y)) {
                generatedSearchPoints[i] = Vector3.zero;
                continue;
            }

            // set in array for further processing
            generatedSearchPoints[i] = tempLoc;
        }

        float bestDist = -Mathf.Infinity;
        int bestIndex = 0;
        float calcDist = 0;

        // loop and choose the farthest point
        for (int i=0; i<10; i++)
        {
            if (generatedSearchPoints[i] == Vector3.zero) {
                continue;
            }

            calcDist = (generatedSearchPoints[i] - prey.transform.position).sqrMagnitude;
            if (calcDist < bestDist) {
                continue;
            }

            bestDist = calcDist;
            bestIndex = i;
        }
        
        if (generatedSearchPoints[bestIndex] == Vector3.zero) {
            return location;
        }

        return generatedSearchPoints[bestIndex];
    }

    protected virtual void UpdateArea(Vector3 location, bool approximate = true)
    {
        if (predatorAI == null) {
            return;
        }

        if (approximate) {
            approxPreyLocation = GetApproxPreyArea(location);
        }
        else {
            approxPreyLocation = location;
        }

        lastPreyLocation = approxPreyLocation;
        predatorAI.UpdateEndPoint(approxPreyLocation);
    }

    protected virtual IEnumerator DelayedUpdateAreaCall(object[] parms)
    {
        yield return new WaitForSeconds(0);
        UpdateArea((Vector3) parms[0], (bool) parms[1]);
    }

    #endregion

    #region CALLING & SEARCH

    protected virtual void SetCallTime()
    {
        chosenCallTime = Random.Range(predatorCallTime.x, predatorCallTime.y);
    }

    protected virtual void CallTimer()
    {
        if (!callPredatorByTimer) {
            return;
        }

        if (state != State.Wait) {
            return;
        }

        _callTimer += Time.deltaTime;
        if (_callTimer < chosenCallTime) {
            return;
        }

        ResetCallTimer();
        EnterPredator();
    }

    protected virtual void SetSearchPointsAmount()
    {
        chosenSearchPointsAmount = (int) Random.Range(amountOfSearchPoints.x, amountOfSearchPoints.y);
    }

    #endregion

    #region CALLS FROM PREDATOR AI

    public virtual Vector3 RequestPreyArea()
    {
        if (prey == null) {
            return Vector3.zero;
        }

        if (alwaysUpdatePreyArea) {
            approxPreyLocation = GetApproxPreyArea(prey.transform.position);
            return approxPreyLocation;
        }
        
        // AI did some search points, meaning it's not first entry
        // OR if saw enemy -> input last location
        if (searchPointsDone > 0 || sawEnemyOnce) {
            approxPreyLocation = GetApproxPreyArea(lastPreyLocation);
            return approxPreyLocation;
        }

        // if never exit true -> search points will reset to 0 eventually but AI won't exit
        // keep the input as last prey location
        if (neverExit && !isExited) {
            approxPreyLocation = GetApproxPreyArea(lastPreyLocation);
            return approxPreyLocation;
        }
        
        // AI just entered so input the prey location regardless
        lastPreyLocation = prey.transform.position;
        approxPreyLocation = GetApproxPreyArea(prey.transform.position);
        return approxPreyLocation;
    }

    public virtual bool IncrementSearchPointsDone()
    {
        searchPointsDone++;

        if (neverExit) {
            if (searchPointsDone >= chosenSearchPointsAmount) {
                ResetFinishedSearchPoints();
            }

            return false;
        }

        if (searchPointsDone >= chosenSearchPointsAmount) {
            ExitPredator();
            return true;
        }

        return false;
    }

    public virtual void ExitSuccess()
    {
        isExited = true;
        isForcedExit = false;
        state = State.Wait;
        onPredatorExit.Invoke();
    }

    #endregion

    #region NOISE METER
    
    protected virtual void CheckNoise()
    {
        if (noiseMeter >= noiseMaximum) {
            noiseMeter = 0;
            EnterPredator();
            return;
        }

        if (noiseMeter < 0) {
            noiseMeter = 0;
            return;
        }
    }

    protected virtual void DropNoise()
    {
        if (!dropNoiseOverTime) {
            _dropNoiseTimer = 0;
            return;
        }

        if (noiseMeter == 0) {
            return;
        }

        _dropNoiseTimer += Time.deltaTime;
        if (_dropNoiseTimer >= dropNoisePointEvery) {
            _dropNoiseTimer = 0;
            noiseMeter -= 1;
        }

        if (noiseMeter < 0) {
            noiseMeter = 0;
        }
    }
    
    #endregion

    #region APIs

    public virtual void SetPredator(PredatorBehaviour ai)
    {
        if (ai == null) {
            return;
        }

        predatorAI = ai;
    }

    public virtual void RemovePredator()
    {
        predatorAI = null;
    }

    // call AI to enter
    public virtual void EnterPredator(int entryPointIndex = -1)
    {
        if (predatorAI == null || prey == null) {
            ShowWarning("Operation Skipped: EnterPredator() - either no predator AI recognised or no prey object set.");
            return;
        }

        noiseMeter = 0;

        // if director is already sending the predator to hunt
        if (state == State.Hunt) {
            ShowWarning("Operation Skipped: EnterPredator() - predator is already entered.");
            return;
        }

        // if director is exiting the AI
        if (state == State.Exit) {
            FromExitToHunt();
            return;
        }

        if (entryPointIndex > -1) 
        {
            if (entryPointIndex <= entryAndExitPoints.Length - 1) {
                if (entryAndExitPoints[entryPointIndex].entryPoint) {
                    SpawnPredator(entryPointIndex);
                    return;
                }
                
                ShowWarning("Operation skipped: the passed entry point is not marked as an entry point in the array. Please make sure you flag location in the array as an entry point.");
                return;
            }
            
            ShowWarning("Entry point index passed is bigger than array of entry points. Please pass a valid index.");
            return;
        }

        int max = entryAndExitPoints.Length;
        if (max == 0) {
            ShowWarning("Operation skipped: no entry point added in the array [EntryAndExitPoints].");
            return;
        }

        // get the closest entry point and spawn AI
        float smallestDist = Mathf.Infinity;
        int chosenLocIndex = -1;
        EntryAndExitPoint item;

        for (int i=0; i<max; i++) {
            item = entryAndExitPoints[i];
            
            if (!item.entryPoint) {
                continue;
            }

            float distanceDiff = (item.location - prey.transform.position).sqrMagnitude;
            if (distanceDiff <= smallestDist) {
                smallestDist = distanceDiff;
                chosenLocIndex = i;
            }
        }

        SpawnPredator(chosenLocIndex);
    }
    
    // make AI leave
    public virtual void ExitPredator(int exitPointIndex = -1, bool forceExit=false)
    {
        if (predatorAI == null || prey == null) {
            ShowWarning("Operation Skipped: ExitPredator() - either no predator AI found or no prey object set.");
            return;
        }

        if (state == State.Wait) {
            ShowWarning("Operation skipped: ExitPredator() - there is no AI entered.");
            return;
        }

        // to lose lock on any target or any other different state
        if (forceExit) {
            predatorAI.blaze.friendly = true;
            predatorAI.blaze.SetState(BlazeAI.State.normal);
            isForcedExit = true;
        }

        if (exitPointIndex > -1) 
        {
            if (exitPointIndex <= entryAndExitPoints.Length - 1) {
                if (entryAndExitPoints[exitPointIndex].exitPoint) {
                    InstructToExit(exitPointIndex);
                    return;
                }
                
                ShowWarning("Operation skipped: the passed entry point is not marked as an exit point in the array. Please make sure you flag location in the array as an exit point.");
                return;
            }
            
            ShowWarning("Entry point index passed is bigger than array of exit points.");
            return;
        }

        int max = entryAndExitPoints.Length;
        if (max == 0) {
            ShowWarning("Operation skipped: no exit point added in the array [EntryAndExitPoints].");
            return;
        }

        // get the closest exit point
        float smallestDist = Mathf.Infinity;
        int chosenLocIndex = -1;
        EntryAndExitPoint item;

        for (int i=0; i<max; i++) {
            item = entryAndExitPoints[i];
            
            if (!item.exitPoint) {
                continue;
            }

            float distanceDiff = (item.location - predatorAI.transform.position).sqrMagnitude;
            if (distanceDiff <= smallestDist) {
                smallestDist = distanceDiff;
                chosenLocIndex = i;
            }
        }

        InstructToExit(chosenLocIndex);
    }

    // instant despawn of the AI
    public virtual void Despawn()
    {
        if (predatorAI == null) {
            ShowWarning("Operation skipped: ForceReset() - no predator AI found.");
            return;
        }

        ResetFinishedSearchPoints();
        predatorAI.ForceReset();
    }

    public virtual void MoveToLocation(Vector3 location, bool approximate = true)
    {
        if (predatorAI == null) {
            ShowWarning("Operation Skipped: MoveToLocation() - there is no predator AI recognised.");
            return;
        }

        predatorAI.QuitIdle();

        StopCoroutine("DelayedUpdateAreaCall");
        object[] parms = new object[2] {location, approximate};
        StartCoroutine("DelayedUpdateAreaCall", parms);
    }

    public virtual void AddNoise(int points) 
    {
        if (state != State.Wait) {
            return;
        }

        noiseMeter += points;
        CheckNoise();
    }

    public virtual void SetNoiseTo(int setPoint)
    {
        if (state != State.Wait) {
            return;
        }
        
        noiseMeter = setPoint;
        CheckNoise();
    }

    // set the call timer to passed parameter value
    public virtual void SetCallTimer(float time)
    {
        _callTimer = time;
    }

    // increase the timer to make predator arrive faster than usual
    public void IncreaseCallTimer(float seconds)
    {
        _callTimer += seconds;
    }

    public virtual void ResetCallTimer()
    {
        _callTimer = 0;
        SetCallTime();
    }

    public virtual void ResetFinishedSearchPoints()
    {
        searchPointsDone = 0;
    }

    #endregion

    #region EDITOR SPECIFIC

    void ShowWarning(string msg)
    {
        #if UNITY_EDITOR
        if (!showWarnings || msg.Length == 0 || msg == null) {
            return;
        }

        Debug.LogWarning(msg);
        #endif
    }

    #if UNITY_EDITOR
    
    // this is a Unity method
    void OnDrawGizmosSelected()
    {
        DrawEntryAndExitPoints();
        DrawApproximationRadius();
    }

    void DrawEntryAndExitPoints()
    {
        if (!showPoints) {
            return;
        }

        if (entryAndExitPoints == null) {
            return;
        }

        Gizmos.color = new Color(1f, 0.3f, 0f);
        Color rayColor = new Color(1f, 0.6f, 0.0047f);
        string pointType = "";

        int pointsMax = entryAndExitPoints.Length;
        for (int i=0; i<pointsMax; i++) 
        {
            EntryAndExitPoint item = entryAndExitPoints[i];
            Gizmos.DrawWireSphere(item.location, 0.7f);

            RaycastHit hit;
            if (Physics.Raycast(item.location, -Vector3.up, out hit, Mathf.Infinity, Physics.AllLayers)) {
                Debug.DrawRay(item.location, hit.point - item.location, rayColor, 0.1f);
                
                UnityEditor.Handles.color = new Color(1f, 0.3f, 0f);
                UnityEditor.Handles.DrawWireDisc(hit.point, transform.up, 0.5f);
            }
            
            pointType = "";

            if (item.entryPoint && !item.exitPoint) {
                pointType = $"Entry point ({i})";
            }

            if (item.exitPoint && !item.entryPoint) {
                pointType = $"Exit point ({i})";
            }

            if (item.entryPoint && item.exitPoint) {
                pointType = $"Entry & exit point ({i})";
            }

            if (!item.entryPoint && !item.exitPoint) {
                pointType = $"Not set as anything ({i})";
            }

            UnityEditor.Handles.Label(item.location + new Vector3(0, 2, 0), pointType);
        }
    }

    void DrawApproximationRadius()
    {
        if (!showLocationApproximation || prey == null) {
            return;
        }

        Gizmos.color = new Color(1f, 0.3f, 0f);
        Color rayColor = new Color(1f, 0.6f, 0.0047f);
        RaycastHit hit;
        if (Physics.Raycast(prey.transform.position, -Vector3.up, out hit, Mathf.Infinity, Physics.AllLayers)) {
            Debug.DrawRay(prey.transform.position, hit.point - prey.transform.position, rayColor, 0.1f);
            UnityEditor.Handles.color = new Color(1f, 0.3f, 0f);
            UnityEditor.Handles.DrawWireDisc(hit.point, transform.up, preyLocationApproximation);
        }
    }

    #endif

    #endregion
}