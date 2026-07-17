using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    [RequireComponent(typeof(Rigidbody))]
    public class RigidbodyControllerModule : MonoBehaviour
    {
        #region VARIABLES

        [Header("MAIN SETTINGS")]
        [SerializeField] private float Mass = 60;
        [SerializeField] private float Force = 60;
        [SerializeField] private float Torque = 2.5f;
        [SerializeField] private ForceMode Mode = ForceMode.Force;
        public float MaxVelocity = 1;
        private float defaultMaxVelocity = 1;
        private float dashMaxVelocity = 1;

        [Header("DASH SETTINGS")]
        public float dashForce = 10f;
        public float dashCooldown = 1f;
        private float dashTimer = 0f;
        public float dashMaxVelocityMultiplier = 2;

        [Header("JUMP SETTINGS")]
        public float jumpForce = 5f;

        [Header("GROUND DETECTION SETTINGS")]
        public Transform rayCastTransform;
        [SerializeField] private LayerMask groundLayerMask;
        public bool isGrounded = false;
        [SerializeField] private float groundCheckDistance = 0.2f;
        [SerializeField] private Vector3 groundOffset;

        [Header("REFERENCES")]
        [SerializeField] private AnimationControllerModule animationController;
        private Rigidbody RB;
        private bool MoveInDirection;
        private Vector3 TargetDirection;
        private bool jumpTriggered = false;

        #endregion

        #region PROPERTIES

        public Rigidbody Rigidbody
        {
            get { return RB; }
            set { RB = value; }
        }

        #endregion

        #region INITIALIZATION

        private void Start()
        {
            RB = RB ? RB : GetComponent<Rigidbody>();
            RB.mass = Mass;

            defaultMaxVelocity = MaxVelocity;
            dashMaxVelocity = MaxVelocity * dashMaxVelocityMultiplier;

            CheckGround();

            if (!isGrounded)
            {
                // The player is falling
                animationController.ResetJumpState();
                animationController.SetFallState();
            }
        }

        private void OnEnable()
        {
            EventManager.AddListener(Manager.OnLevelStartedEvent, Initialize);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(Manager.OnLevelStartedEvent, Initialize);
        }

        private void Initialize()
        {
            if (Manager.Instance)
            {
                dashCooldown = Manager.Instance.GetSprintDuration();
            }
        }

        #endregion

        #region MAIN UPDATE

        private void Update()
        {
            // Update dash timer
            if (dashTimer > 0f)
            {
                dashTimer -= Time.deltaTime;
                MaxVelocity = dashMaxVelocity;
            }
            else
            {
                MaxVelocity = defaultMaxVelocity;
                animationController.ResetRunState();
            }

            // Check if player is grounded
            CheckGround();
        }

        private void FixedUpdate()
        {
            if (RB != null)
            {
                if (MoveInDirection)
                {
                    var force = dashTimer > 0 ? dashForce : Force;

                    // Apply force in the horizontal direction
                    Vector3 horizontalForce = new Vector3(Mass * force * transform.forward.normalized.x, 0, Mass * force * transform.forward.normalized.z);
                    RB.AddForce(horizontalForce, Mode);

                    // Limit velocity
                    float targetVelocity = dashTimer > 0 ? dashMaxVelocity : MaxVelocity;
                    Vector3 horizontalVelocity = new Vector3(RB.linearVelocity.x, 0, RB.linearVelocity.z);
                    horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, targetVelocity);
                    RB.linearVelocity = new Vector3(horizontalVelocity.x, RB.linearVelocity.y, horizontalVelocity.z);
                }
                else
                {
                    // Stop the player when not moving
                    RB.linearVelocity = new Vector3(0, RB.linearVelocity.y, 0);
                }

                // Rotation setup
                if (RB.linearVelocity.magnitude > 0.1f)
                {
                    Quaternion lookRotation = Quaternion.LookRotation(TargetDirection, Vector3.up);
                    Quaternion targetRotation = Quaternion.Euler(0, lookRotation.eulerAngles.y, 0);
                    RB.MoveRotation(Quaternion.Lerp(RB.rotation, targetRotation, Time.fixedDeltaTime * Torque));
                }

                // Jump
                if (jumpTriggered)
                {
                    RB.AddForce(Vector3.up * jumpForce * RB.mass, ForceMode.Impulse);
                    jumpTriggered = false;
                }

                // Jump Animation
                if (!isGrounded)
                {
                    if (RB.linearVelocity.y < 0f)
                    {
                        // The player is falling
                        animationController.ResetJumpState();
                        animationController.SetFallState();
                    }
                    else
                    {
                        animationController.SetJumpState();
                    }
                }
            }
        }

        public void SetTargetDir(Vector3 dir)
        {
            TargetDirection = dir;
        }

        #endregion

        #region MOVEMENT

        public void Move()
        {
            if (!MoveInDirection)
            {
                animationController.SetWalkState();
                MoveInDirection = true; 
            }
        }

        public void ForceMove()
        {
            animationController.ForceSetWalkState();
            MoveInDirection = true;
        }

        public void SetMaxVelocity(float velocity)
        {
            defaultMaxVelocity = MaxVelocity = velocity;
            dashMaxVelocity = velocity * dashMaxVelocityMultiplier;
        }

        #endregion

        #region ROTATION

        public void BounceBack()
        {
            TargetDirection = -RB.linearVelocity.normalized;
            transform.Rotate(0f, 180f, 0f);
        }

        #endregion

        #region DASH

        public void Dash()
        {
            if (dashTimer <= 0f)
            {
                animationController.SetRunState();
                dashTimer = dashCooldown;
            }
        }

        #endregion

        #region JUMP

        public void Jump()
        {
            if (isGrounded && RB)
            {
                jumpTriggered = true;
            }
        }

        #endregion

        #region GROUND CHECK

        private void CheckGround()
        {
            var target = rayCastTransform ? rayCastTransform : transform;

            RaycastHit hit;
            bool hitGround = Physics.Raycast(
                target.position + groundOffset,
                Vector3.down,
                out hit,
                groundCheckDistance,
                groundLayerMask
            );

            if (hitGround)
            {
                //if (!isGrounded)
                //{
                    // Landed
                    animationController.ResetFallState();
                    animationController.ResetJumpState(); // <- make sure jump is off too
                    isGrounded = true;
                //}
            }
            else
            {
                //if (isGrounded)
                //{
                    // Just left the ground
                    isGrounded = false;

                    if (RB.linearVelocity.y > 0f)
                    {
                        animationController.SetJumpState();
                    }
                    else
                    {
                        animationController.SetFallState();
                    }
                //}
            }
        }


        #endregion


    }
}