using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class PlayerTouchInput : MonoBehaviour
    {
        #region VARIABLES

        [Header("MAIN SETTINGS")]
        public float deadZone = 10f;
        private Vector2 touchStartPosition;
        private Vector2 jumpTouchStartPosition;
        private Vector2 touchEndPosition;
        private float touchStartTime;
        private bool isLongPress = false;
        [SerializeField] private bool isActive;

        [Header("DASH SETTINGS")]
        [HumanClashIdentity] private string SprinterIdentity = "Sprinter";
        public float dashSwipeThreshold = 200f;

        [Header("JUMP SETTINGS")]
        public float jumpThreshold = 5f;
        public float jumpholdTime = 1f;

        [Header("EVENTS")]
        [HumanClashEvent, SerializeField] private string GameStartEvent;

        [Header("REFERENCES")]
        public RigidbodyControllerModule rigidbodyController;

        private bool touchEnded = false;

        #endregion

        #region INITIALIZATION

        private void OnEnable()
        {
            EventManager.AddListener(GameStartEvent, Initialize);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(GameStartEvent, Initialize);
        }

        public void Initialize()
        {
            isActive = true;
        }

        #endregion

        #region MAIN UPDATE

        private void Update()
        {
            if (!isActive) return;

            // Check for touch input
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.touches.Count > 0)
            {
                TouchControl touch = touchscreen.touches[0];

                if (touch.press.ReadValue() > 0f) // Check if the touch is being pressed
                {
                    // Skip input if touching UI
                    if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.touchId.ReadValue()))
                    {
                        return;
                    }

                    touchEnded = false; // Reset the flag
                    switch (touch.phase.ReadValue())
                    {
                        case TouchPhase.Began:
                            touchStartPosition = touch.position.ReadValue();
                            jumpTouchStartPosition = touch.position.ReadValue();
                            touchStartTime = Time.time;
                            isLongPress = false;
                            break;
                        case TouchPhase.Moved:
                        case TouchPhase.Stationary:
                            touchEndPosition = touch.position.ReadValue();

                            Vector2 direction = (touchEndPosition - touchStartPosition);
                            if (direction.magnitude > deadZone)
                            {
                                rigidbodyController.Move();
                                rigidbodyController.SetTargetDir(new Vector3(direction.normalized.x, 0, direction.normalized.y));
                            }

                            if (Time.time - touchStartTime > 1f && !isLongPress)
                            {
                                isLongPress = true;
                            }

                            touchStartPosition = touch.position.ReadValue();

                            break;
                    }
                }
                else if (!touchEnded && touch.phase.ReadValue() == TouchPhase.Ended)
                {
                    touchEnded = true; // Set the flag
                    Vector2 jumpDistance = touch.position.ReadValue() - jumpTouchStartPosition;
                    if (jumpDistance.magnitude < jumpThreshold && Time.time - touchStartTime > jumpholdTime)
                    {
                        rigidbodyController.Jump();
                        rigidbodyController.Move();
                    }
                }
            }
            else
            {
                touchEnded = false; // Reset the flag when there's no touch
            }
        }

        #endregion

        #region TRIGGER SETUP

        private void OnTriggerEnter(Collider other)
        {
            var identity = other.GetComponent<IdentityBase>();
            if (identity)
            {
                if (identity.Name.Equals(SprinterIdentity))
                {
                    if (rigidbodyController)
                    {
                        rigidbodyController.Dash();
                    }
                }
            }
        }

        #endregion
    }
}