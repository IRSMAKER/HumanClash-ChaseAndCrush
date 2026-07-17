using KikiNgao.SimpleBikeControl;
using UnityEngine;
using UnityEngine.Events;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class LevelControllerModule : MonoBehaviour
    {
        #region VARIABLES

        [SerializeField] private int level = 1;
        public float LevelUpFactor = 0.1f;
        public float SpeedUpFactor = 0.1f;
        public float velocityMultiplier = 2f;
        public AnimationCurve sizeCurve; // animation curve for player size

        [SerializeField] private RigidbodyControllerModule rigidbodyController;
        public UnityEvent<int> OnLevelUp = new UnityEvent<int>();

        #endregion

        #region PROPERTIES

        public int CurrentLevel
        {
            get { return level; }
        }

        #endregion

        #region INITIALIZATION

        private void Start()
        {
            rigidbodyController = rigidbodyController ? rigidbodyController : GetComponent<RigidbodyControllerModule>();

            InitializeSettings();
        }

        private void InitializeSettings()
        {
            if (Manager.Instance)
            {
                // Get scale factor
                var scale = Manager.Instance.GetPlayerScaleUpFactor();
                if (scale != null)
                {
                    LevelUpFactor = (float)scale;
                }

                // Get speed factor
                var speed = Manager.Instance.GetPlayerSpeedUpFactor();
                if (speed != null)
                {
                    SpeedUpFactor = (float)speed;
                }

                // Get scale curve
                var curve = Manager.Instance.GetPlayerScaleUpAnimationCurve();
                if (curve != null)
                {
                    sizeCurve = curve;
                }
            }
        }

        #endregion

        #region LEVEL UP LOGIC

        public void LevelUp()
        {
            // Increase level
            level++;

            // Increase player size
            IncreasePlayerSize();

            // Increase max velocity
            IncreaseMaxVelocity();

            // Invoke the event
            OnLevelUp.Invoke(CurrentLevel);

            EventManager.TriggerEvent(Manager.OnAnyPlayerLevelChangedEvent);
        }

        public void LevelUp(int levelToSet)
        {
            // Increase level
            if (levelToSet > level)
            {
                level = levelToSet;
            }

            // Increase player size
            //IncreasePlayerSize();

            // Increase max velocity
            IncreaseMaxVelocity();

            // Invoke the event
            OnLevelUp.Invoke(CurrentLevel);

            EventManager.TriggerEvent(Manager.OnAnyPlayerLevelChangedEvent);
        }

        private void IncreasePlayerSize()
        {
            // Calculate new scale
            if (GetComponentInParent<SimpleBike>())
            {
                float newScale = 1 + (level * LevelUpFactor * sizeCurve.Evaluate(level));

                // Apply new scale
                GetComponentInParent<SimpleBike>().transform.localScale = new Vector3(newScale, newScale, newScale);
            }
            else
            {
                float newScale = 1 + (level * LevelUpFactor * sizeCurve.Evaluate(level));

                // Apply new scale
                transform.localScale = new Vector3(newScale, newScale, newScale);
            }
        }

        private void IncreaseMaxVelocity()
        {
            if (rigidbodyController)
            {
                rigidbodyController.SetMaxVelocity(1 + (level * SpeedUpFactor * velocityMultiplier)); // adjust the multiplier as needed
            }
        }

        #endregion
    }
}