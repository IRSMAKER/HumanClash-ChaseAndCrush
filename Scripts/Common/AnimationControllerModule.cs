using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class AnimationControllerModule : MonoBehaviour
    {
        #region VARIABLES

        public bool IsPlayer;
        [Header("STATE SETTINGS")]
        [SerializeField] private string IdleStateName = "Idle";
        [SerializeField] private string WalkStateName = "Walk";
        [SerializeField] private string RunStateName = "Run";
        [SerializeField] private string JumpStateName = "Jumping";
        [SerializeField] private string FallStateName = "Falling";

        [Header("PARAMETERS SETTINGS")]
        [SerializeField] private string SpeedParameterName = "Speed";

        [Header("BLEND TREE TRANSITION SETTINGS")]
        [SerializeField] private float transitionSpeed = 0.1f;

        [Header("DASH SETTINGS")]
        [SerializeField] private float WalkAnimationSpeed = 0.5f;
        [SerializeField] private float RunAnimationSpeed = 1f;

        [Header("REFERENCES")]
        [SerializeField] private Animator animator;

        private bool runStateSet;
        private bool jumpStateSet;
        private bool fallStateSet;

        public UnityEvent OnSprintStart;
        public UnityEvent OnSprintEnd;

        #endregion

        #region COMMON METHODS

        private IEnumerator AnimateSpeedToCoroutine(float speed)
        {
            var currentSpeed = animator.GetFloat(SpeedParameterName);
            if (speed > currentSpeed)
            {
                while (currentSpeed < speed - (transitionSpeed * Time.fixedDeltaTime))
                {
                    animator.SetFloat(SpeedParameterName, currentSpeed + (transitionSpeed * Time.fixedDeltaTime));

                    if (currentSpeed == speed - (transitionSpeed * Time.fixedDeltaTime))
                    {
                        currentSpeed = speed;
                    }

                    currentSpeed = animator.GetFloat(SpeedParameterName);

                    yield return 0;
                }
            }
            else
            {
                while (currentSpeed > speed + (transitionSpeed * Time.fixedDeltaTime))
                {
                    animator.SetFloat(SpeedParameterName, currentSpeed - (transitionSpeed * Time.fixedDeltaTime));

                    if (currentSpeed == speed + (transitionSpeed * Time.fixedDeltaTime))
                    {
                        currentSpeed = speed;
                    }

                    currentSpeed = animator.GetFloat(SpeedParameterName);

                    yield return 0;
                }
            }
        }

        #endregion

        #region WALK ANIMATION SETUP

        public void SetIdleState()
        {
            animator.Play(IdleStateName);
        }

        #endregion

        #region WALK ANIMATION SETUP

        public void SetWalkState()
        {
            if (IsPlayer)
            {
                //animator.SetFloat(SpeedParameterName, WalkAnimationSpeed);
                StartCoroutine(AnimateSpeedToCoroutine(WalkAnimationSpeed));
            }
            else
                animator.Play(WalkStateName);
        }

        public void ForceSetWalkState()
        {
            if (IsPlayer)
            {
                animator.SetFloat(SpeedParameterName, WalkAnimationSpeed);
            }
            else
                animator.Play(WalkStateName);
        }

        #endregion

        #region DASH ANIMATION SPEED SETUP

        public void SetRunState()
        {
            if (!runStateSet)
            {
                if (IsPlayer)
                {
                    //animator.SetFloat(SpeedParameterName, RunAnimationSpeed);
                    StartCoroutine(AnimateSpeedToCoroutine(RunAnimationSpeed));
                }
                else
                {
                    animator.Play(RunStateName);
                }

                OnSprintStart.Invoke();

                runStateSet = true;
            }
        }

        public void ResetRunState()
        {
            if (runStateSet)
            {
                if (IsPlayer)
                {
                    //animator.SetFloat(SpeedParameterName, WalkAnimationSpeed);
                    StartCoroutine(AnimateSpeedToCoroutine(WalkAnimationSpeed));
                }
                else
                {
                    animator.Play(WalkStateName);
                }

                OnSprintEnd.Invoke();

                runStateSet = false;
            }
        }

        #endregion

        #region JUMP ANIMATION SETUP

        public void SetJumpState()
        {
            if (!jumpStateSet)
            {
                animator.SetBool(JumpStateName, true);

                jumpStateSet = true;
            }
        }

        public void ResetJumpState()
        {
            if (jumpStateSet)
            {
                animator.SetBool(JumpStateName, false);

                jumpStateSet = false;
            }
        }

        #endregion

        #region FALL ANIMATION SETUP

        public void SetFallState()
        {
            if (!fallStateSet)
            {
                animator.SetBool(FallStateName, true);

                fallStateSet = true;
            }
        }

        public void ResetFallState()
        {
            if (fallStateSet)
            {
                animator.SetBool(FallStateName, false);

                fallStateSet = false;
            }
        }

        #endregion
    }
}