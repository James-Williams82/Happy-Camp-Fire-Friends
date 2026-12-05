using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Lumi.Samples
{
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonController : MonoBehaviour
    {
        [Header("Character")]
        public Animator animator;
        public GameObject mainCam;
        public CharacterController controller;
        
        public float moveSpeed = 2.5f;
        public float rotationSmoothTime = 0.12f;
        public float speedChangeRate = 10.0f;
        
        private float speed;
        private float targetRotation = 0.0f;
        private float rotationVelocity;
        private int walkingAnimID;

        [Header("Camera")] 
        public Transform cameraTransform;
        public Transform target;
        public LayerMask cameraLayerMask = 1 << 0;
        public float targetDistance = 5.0f;
        public float camSpeed = 3.15f;

        public float yMinLimit = -20f;
        public float yMaxLimit = 80f;
    
        private float targetx = 0.0f;
        private float targety = 0.0f;
        private float distance = 5f;

        private void Start()
        {
            walkingAnimID = Animator.StringToHash("Walking");
            
            Vector3 angles = transform.eulerAngles;
            targetx = angles.y;
            targety = angles.x;
        
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void Update()
        {

            
#if ENABLE_INPUT_SYSTEM
            int moveX = (Keyboard.current[Key.D].isPressed ? 1 : 0) +  (Keyboard.current[Key.A].isPressed ? -1 : 0);
            int moveY = (Keyboard.current[Key.W].isPressed ? 1 : 0) +  (Keyboard.current[Key.S].isPressed ? -1 : 0);
#else
            int moveX = (Input.GetKey(KeyCode.D) ? 1 : 0) +  (Input.GetKey(KeyCode.A) ? -1 : 0);
            int moveY = (Input.GetKey(KeyCode.W) ? 1 : 0) +  (Input.GetKey(KeyCode.S) ? -1 : 0);
#endif
            
            float targetSpeed = moveSpeed;

            if (moveX == 0 && moveY == 0) targetSpeed = 0.0f;
            
            float currentSpeed = new Vector3(controller.velocity.x, 0.0f, controller.velocity.z).magnitude;
            float speedOffset = 0.1f;
            
            if (currentSpeed < targetSpeed - speedOffset || currentSpeed > targetSpeed + speedOffset)
            {
                speed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * speedChangeRate);
                speed = Mathf.Round(speed * 1000f) / 1000f;
            }
            else
            {
                speed = targetSpeed;
            }
    
            Vector3 inputDirection = new Vector3(moveX, 0.0f, moveY).normalized;

            bool inputAttemptingMove = (moveX != 0 || moveY != 0);
            if (inputAttemptingMove)
            {
                targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg + mainCam.transform.eulerAngles.y;
                float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetRotation, ref rotationVelocity, rotationSmoothTime);

                transform.rotation = Quaternion.Euler(0.0f, rotation, 0.0f);
            }
            
            Vector3 targetDirection = Quaternion.Euler(0.0f, targetRotation, 0.0f) * Vector3.forward;

            controller.Move(targetDirection.normalized * (speed * Time.deltaTime));
            
            animator.SetBool(walkingAnimID, inputAttemptingMove);
        }
        
        void LateUpdate()
        {
#if ENABLE_INPUT_SYSTEM
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            targetx += mouseDelta.x * Time.deltaTime * camSpeed;
            targety -= mouseDelta.y * Time.deltaTime * camSpeed;
#else
            targetx += Input.GetAxis("Mouse X") * camSpeed;
            targety -= Input.GetAxis("Mouse Y") * camSpeed;
#endif
            
            targety = ClampAngle(targety, yMinLimit, yMaxLimit);
            
            Quaternion rotation = Quaternion.Euler(targety, targetx, 0);
        
            Vector3 direction = cameraTransform.position - target.position;
            bool rayHit = Physics.Raycast(target.position, direction.normalized, out RaycastHit hit, targetDistance,
                cameraLayerMask);
        
            distance = (rayHit) ? hit.distance : targetDistance;
        
            Vector3 negDistance = new Vector3(0.0f, 0.0f, -distance);
            Vector3 position = rotation * negDistance + target.position;

            cameraTransform.rotation = rotation;
            cameraTransform.position = position;
        }

        public static float ClampAngle(float angle, float min, float max)
        {
            if (angle < -360f) angle += 360f;
            if (angle > 360f) angle -= 360f;
            return Mathf.Clamp(angle, min, max);
        }
    }
}