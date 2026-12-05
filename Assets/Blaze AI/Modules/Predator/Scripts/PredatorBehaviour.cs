using UnityEngine;
using System.Collections;
using UnityEngine.Events;

namespace BlazeAISpace
{
    [AddComponentMenu("Blaze AI/Modules/Predator/Predator Behaviour")]
    public class PredatorBehaviour : BlazeBehaviour
    {
        #region PROPERTIES

        public string walkAnim;
        [Min(0)] public int walkSpeed = 3;

        public string runAnim;
        [Min(0)] public int runSpeed = 7;

        [Tooltip("Suspicious walk plays when the predator is a certain distance close to the player. So you can make it move slower and add a more focused walk/alert animation to give more suspense to the game.")]
        public bool useSuspiciousWalk;
        public string suspiciousWalkAnim;
        [Min(0)] public float suspiciousWalkSpeed = 2;
        [Min(0)] public float suspiciousWalkIfDistance = 8;

        [Min(0)] public float animT = 0.3f;
        [Min(0)] public float turnSpeed = 8;

        [Tooltip("The amount of time to stay searching one point. Set the min and max. A random value will be generated between the two values. For a constant time, let the two values be the same.")]
        [Min(0)] public Vector2 searchPointTime = new Vector2(3, 6);
        [Tooltip("Set searching animations. A random one will be chosen each time.")]
        public string[] searchAnims;

        [Tooltip("Avoid the AI from stopping too close to obstacles.")]
        public bool avoidStopNearObstacles = true;
        [Min(0)] public float detectionRayDistance = 2;
        public Vector3 rayPosition;
        [Tooltip("Shows the ray in scene view as red ray.")]
        public bool showObstacleRay;
        [Tooltip("The layers of the obstacles you want to avoid the AI standing too close to.")]
        public LayerMask obstacleLayers = Physics.AllLayers;
        [Range(0, 10), Tooltip("Chances of turning (in search point) to the opposite side if an obstacle is detected. If set to 0, the AI will never turn instead it'll only stop when a ray hits something. If set to 10, the AI will always turn.")] 
        public int turningAroundChance = 5;
        public float turningAroundSpeed = 2;

        public bool useAudios;
        [Min(0)] public Vector2 playAudioEvery = new Vector2(8, 15);
        public AudioClip[] audioClips;

        public UnityEvent onSearchPointEnter;
        public UnityEvent onSearchPointExit;
        public UnityEvent onSuspicionEnter;
        public UnityEvent onSuspicionExit;

        #endregion

        #region BEHAVIOUR VARS

        public BlazeAI blaze {private set; get; }
        protected bool isStarted = false;
        PredatorDirector director;

        State state = State.None;
        public enum State 
        {
            None,
            Searching,
            Exiting
        }

        protected Vector3 approxLoc;
        protected Vector3 endPoint;
        protected Vector3 lastExitPoint;
        protected Vector3 pointToTurnTo;

        protected bool isIdle;
        protected bool usingMovementTurning;
        protected bool shouldTurn;
        protected bool isMovedOnce;
        protected bool isPointCreatedByUnreachable;
        protected bool isSusEnter;
        protected bool isAudioTriggered;

        protected float distanceToEndPoint;

        protected string rightTurnAnim;
        protected string leftTurnAnim;

        #endregion
        
        #region MAIN METHODS

        void OnStart()
        {
            isStarted = true;
            blaze = GetComponent<BlazeAI>();

            if (PredatorDirector.instance) {
                director = PredatorDirector.instance;
                director.SetPredator(this);
            }
        }

        public override void Open()
        {
            if (!isStarted) {
                OnStart();
            }

            usingMovementTurning = blaze.waypoints.useMovementTurning;

            if (state == State.Exiting) {
                endPoint = lastExitPoint;
            }
            else {
                endPoint = director.RequestPreyArea();
            }

            SetToAudioManager(false);
        }

        public override void Close()
        {
            StopAllCoroutines();
            ResetFlags();
            SetToAudioManager(true);
        }
        
        public override void Main()
        {
            if (OffMeshToBypass()) {
                return;
            }
            
            CheckStates();
            RunSuspiciousEvents();

            if (!isAudioTriggered && state == State.Searching) {
                StopCoroutine("PlayAudio");
                StartCoroutine("PlayAudio");
            }
        }

        void OnDrawGizmosSelected()
        {
            if (showObstacleRay) {
                Debug.DrawRay(transform.position + rayPosition, transform.TransformDirection(Vector3.forward) * detectionRayDistance, Color.red);
            }
        }

        void ResetFlags()
        {
            isIdle = false;
            isMovedOnce = false;
            shouldTurn = false;
            isPointCreatedByUnreachable = false;
            isSusEnter = false;
            isAudioTriggered = false;
        }

        void OnValidate()
        {
            if (blaze == null) {
                blaze = GetComponent<BlazeAI>();
            }
        }

        #endregion

        #region STATES AND MOVEMENT

        protected virtual void CheckStates()
        {
            switch (state)
            {
                case State.Searching:
                    Searching();
                    break;
                case State.Exiting:
                    Exiting();
                    break;
            }
        }

        // sets the AI move animation and speed -> based on distance to prey or endpoint
        protected virtual void SetAnimAndMovement(out string anim, out float speed)
        {
            distanceToEndPoint = blaze.CalculateCornersDistanceFrom(transform.position, endPoint);

            // if too far from approx location
            if (distanceToEndPoint > director.preyLocationApproximation + blaze.navmeshAgent.height + 2 || state == State.Exiting) {
                // close movement turning when running -> to have a clean and fast momentum
                // just like attack state
                blaze.waypoints.useMovementTurning = false;
                anim = runAnim;
                speed = runSpeed;
                return;
            }
            
            if (useSuspiciousWalk && !isPointCreatedByUnreachable) 
            {
                blaze.waypoints.useMovementTurning = usingMovementTurning;

                if (state == State.Searching) {
                    if (director.predatorDistanceToPrey <= suspiciousWalkIfDistance) {
                        anim = suspiciousWalkAnim;
                        speed = suspiciousWalkSpeed;
                        return;
                    }
                }
            
                anim = walkAnim;
                speed = walkSpeed;
                return;
            }
            
            blaze.waypoints.useMovementTurning = usingMovementTurning;
            anim = walkAnim;
            speed = walkSpeed;
        }

        protected virtual IEnumerator Idle()
        {
            isIdle = true;
            isPointCreatedByUnreachable = false;

            onSearchPointEnter.Invoke();

            string searchAnimToUse = "";
            if (searchAnims.Length > 0) {
                searchAnimToUse = searchAnims[Random.Range(0, searchAnims.Length)];
            }
            
            blaze.animManager.Play(searchAnimToUse, animT);
            float searchTime = Random.Range(searchPointTime.x, searchPointTime.y);

            yield return new WaitForSeconds(searchTime);

            if (!IsFinishedSearchPoints()) {
                endPoint = director.RequestPreyArea();
            }
            
            onSearchPointExit.Invoke();
            isIdle = false;

            // if search points reset -> return to normal state
            if (director.neverExit && director.searchPointsDone == 0) {
                blaze.SetState(BlazeAI.State.normal);
            }
        }

        protected virtual void CacheTurnAnims()
        {
            if (blaze.state == BlazeAI.State.normal) {
                rightTurnAnim = blaze.waypoints.rightTurnAnimNormal;
                leftTurnAnim = blaze.waypoints.leftTurnAnimNormal;
                return;
            }
            
            rightTurnAnim = blaze.waypoints.rightTurnAnimAlert;
            leftTurnAnim = blaze.waypoints.leftTurnAnimAlert;
        }

        // set whether the onSuspiciousWalkEvent can be used or not
        protected virtual void RunSuspiciousEvents()
        {
            if (isSusEnter && director.predatorDistanceToPrey > suspiciousWalkIfDistance) {
                onSuspicionExit.Invoke();
                isSusEnter = false;
                return;
            }

            if (useSuspiciousWalk && state == State.Searching && director.predatorDistanceToPrey <= suspiciousWalkIfDistance) {
                if (isSusEnter) {
                    return;
                }

                isSusEnter = true;
                onSuspicionEnter.Invoke();
                return;
            }

            isSusEnter = false;
        }

        protected virtual bool OffMeshToBypass()
        {
            if (!blaze.IfShouldIgnoreOffMesh()) {
                return false;
            }

            if (!isIdle) {
                StartCoroutine("Idle");
            }

            return true;
        }

        #endregion

        #region SEARCHING
        
        protected virtual void Searching()
        {
            // check if AI needs to turn because it's too close to an obstacle
            if (shouldTurn) {
                if (blaze.TurnTo(pointToTurnTo, leftTurnAnim, rightTurnAnim, blaze.waypoints.turningAnimT, turningAroundSpeed))
                {
                    shouldTurn = false;
                    StartCoroutine("Idle");
                }

                return;
            }

            // checks for an obstacle
            if (IsObstacleDetected()) {
                return;
            }
            
            if (isMovedOnce && !blaze.isPathReachable) {
                UnreachableSearchBehaviour();
                return;
            }

            // get movement anim and speed
            string movementAnim = "";
            float movementSpeed = 0;

            SetAnimAndMovement(out movementAnim, out movementSpeed);
            ReachableSearchBehaviour(movementAnim, movementSpeed);
        }

        protected virtual void ReachableSearchBehaviour(string movementAnim, float movementSpeed)
        {
            if (isIdle || shouldTurn) {
                return;
            }

            if (blaze.MoveTo(endPoint, movementSpeed, turnSpeed, movementAnim, animT)) 
            {
                if (!isIdle) {
                    StartCoroutine("Idle");
                }
            }

            isMovedOnce = true;
        }

        protected virtual void UnreachableSearchBehaviour()
        {
            Vector3 tempLoc;
            for (int i=0; i<6; i++) {
                tempLoc = blaze.RandomSpherePoint(transform.position, director.preyLocationApproximation, false);
                if (blaze.CalculateCornersDistanceFrom(transform.position, tempLoc) > director.preyLocationApproximation
                || blaze.CalculateCornersDistanceFrom(transform.position, tempLoc) < blaze.navmeshAgent.height / 2
                || !blaze.IsPathReachable(tempLoc)) {
                    continue;
                }

                endPoint = tempLoc;
                isPointCreatedByUnreachable = true;
                break;
            }

            if (!blaze.IsPathReachable(endPoint)) 
            {
                if (!isIdle) {
                    StartCoroutine("Idle");
                }
            }
        }

        #endregion

        #region EXITING

        protected virtual void Exiting()
        {
            string movementAnim = "";
            float movementSpeed = 0;
            SetAnimAndMovement(out movementAnim, out movementSpeed);

            if (!blaze.IsPathReachable(endPoint)) {
                UnreachableExitBehaviour();
                return;
            }

            ReachableExitBehaviour(movementAnim, movementSpeed);
        }

        protected virtual void ReachableExitBehaviour(string movementAnim, float movementSpeed)
        {
            if (blaze.MoveTo(endPoint, movementSpeed, turnSpeed, movementAnim, animT)) 
            {
                // once reached turn off
                Despawn();
            }
        }

        protected virtual void UnreachableExitBehaviour()
        {
            if (searchAnims.Length == 0) {
                return;
            }
        
            // stay still with search animation until exit point is changed
            // or point becomes reachable
            blaze.animManager.Play(searchAnims[0], animT);
        }

        protected virtual void Despawn()
        {
            gameObject.SetActive(false);
            state = State.None;
            director.ExitSuccess();
            ResetFlags();
            blaze.SetState(BlazeAI.State.normal);
            blaze.friendly = false;
        }

        #endregion
        
        #region OBSTACLE DETECTION AND TURNING
        
        protected bool IsObstacleDetected()
        {
            if (!avoidStopNearObstacles) {
                return false;
            }

            if (distanceToEndPoint > detectionRayDistance) {
                return false;
            }

            if (isIdle || shouldTurn) {
                return false;
            }

            // AI should be facing the end point
            if (Vector3.Dot((endPoint - transform.position).normalized, transform.forward) < 0.8f) {
                return false;
            }
            
            // check for an obstacle using raycast
            RaycastHit hit;
            if (!Physics.Raycast(transform.position + rayPosition, transform.TransformDirection(Vector3.forward), out hit, detectionRayDistance, obstacleLayers))
            {
                return false;
            }
            
            // starting from here means raycast hit something

            if (turningAroundChance == 0) {
                StartCoroutine("Idle");
                return true;
            }

            // cache the anims used for turning
            CacheTurnAnims();
            pointToTurnTo = transform.position - transform.forward;

            if (turningAroundChance == 10) {
                shouldTurn = true;
                return true;
            }

            // calculate chance of turning
            int odds = 10 - turningAroundChance;
            int chanceOfTurning = Random.Range(1, 11);

            if (chanceOfTurning > odds) {
                shouldTurn = true;
                return true;
            }

            shouldTurn = false;
            return true;
        }
        
        #endregion

        #region AUDIOS
        
        protected virtual IEnumerator PlayAudio()
        {
            if (!useAudios) {
                yield break;
            }

            isAudioTriggered = true;
            
            AudioClip chosenClip = null;
            if (audioClips.Length > 0) {
                chosenClip = audioClips[Random.Range(0, audioClips.Length)];
            }

            float chosenTime = Random.Range(playAudioEvery.x, playAudioEvery.y);
            yield return new WaitForSeconds(chosenTime);

            if (blaze.agentAudio.isPlaying) {
                yield break;
            }

            if (chosenClip != null) {
                blaze.PlayAudio(chosenClip);
            }

            isAudioTriggered = false;
        }

        protected virtual void SetToAudioManager(bool shouldAdd)
        {
            if (blaze == null) {
                return;
            }

            if (blaze.audioManager == null) {
                return;
            }

            if (shouldAdd) {
                blaze.audioManager.AddToManager(blaze);
                return;
            }

            blaze.audioManager.RemoveFromManager(blaze);
        }
        
        #endregion

        #region DIRECTOR CALLS

        public virtual void Enter(Vector3 enterLocation)
        {
            endPoint = director.RequestPreyArea();
            transform.position = enterLocation;
            gameObject.SetActive(true);
            state = State.Searching;
        }

        public virtual void Exit(Vector3 exitLocation)
        {
            StopAllCoroutines();
            blaze.SetState(BlazeAI.State.normal);
            isIdle = false;
            endPoint = exitLocation;
            lastExitPoint = exitLocation;
            state = State.Exiting;
        }

        public virtual void ForceReset()
        {
            StopAllCoroutines();
            
            if (blaze != null) {
                blaze.ChangeState("normal");
            }

            Despawn();
        }

        public virtual void QuitIdle()
        {
            StopCoroutine("Idle");
            
            if (isIdle) {
                onSearchPointExit.Invoke();
            }

            isIdle = false;

            // if search points reset -> return to normal state
            if (director.neverExit && director.searchPointsDone == 0) {
                blaze.SetState(BlazeAI.State.normal);
            }
        }

        public virtual bool IsFinishedSearchPoints()
        {
            if (director == null) {
                Debug.LogWarning("Predator Behaviour can't find the director.");
                return false;
            }

            return director.IncrementSearchPointsDone();
        }

        public virtual void SetState(State stateToTurnTo)
        {
            if (!System.Enum.IsDefined(typeof(State), stateToTurnTo)) {
                Debug.LogWarning("Operation skipped: Predator Behaviour state is changing to a state that is not defined.");
                return;
            }

            state = stateToTurnTo;
        }

        public virtual State GetState()
        {
            return state;
        }

        public virtual void UpdateEndPoint(Vector3 location)
        {
            endPoint = location;
        }

        public virtual void Rehunt()
        {
            endPoint = director.RequestPreyArea();
            state = State.Searching;
        }

        #endregion

        #region EDITOR SPECIFIC

        #if UNITY_EDITOR
        
        public bool IsLinkedToBlaze()
        {
            if (blaze == null) {
                blaze = GetComponent<BlazeAI>();
            }

            if (blaze.normalStateBehaviour == this && blaze.alertStateBehaviour == this) {
                return true;
            }

            return false;
        }
        
        #endif

        #endregion

        #region LINKING

        public void LinkToBlaze()
        {
            if (blaze == null) {
                blaze = GetComponent<BlazeAI>();
            }

            if (blaze == null) {
                return;
            }

            blaze.normalStateBehaviour = this;
            blaze.alertStateBehaviour = this;
        }

        #endregion
    }
}