using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class CameraController : MonoBehaviour
    {
        #region VARIABLES

        [Header("SETTINGS")]
        [SerializeField] private MainSettingsClass MainSettings = new();
        [SerializeField] private LockCameraClass LockSettings = new();
        [SerializeField] private Vector3 basePositionOffset;
        [SerializeField] private float LevelZoomMultiplier = 1f;
        [SerializeField] private bool isActive = true;

        [Header("EVENTS")]
        [HumanClashEvent, SerializeField] private string GameStartEvent;

        [Header("REFERENCES")]
        [SerializeField] private Transform Target;
        [SerializeField] private LevelControllerModule playerLevelController;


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

            transform.SetParent(null);

            if (Target == null)
            {
                Target = GameObject.FindGameObjectWithTag("Player").transform;
                if (Target == null)
                {
                    Target = transform;
                }
            }

            basePositionOffset = LockSettings.PositionOffset;
        }

        #endregion

        #region MAIN UPDATE

        private void LateUpdate()
        {
            if (!isActive) return;

            if (Target)
            {
                if (playerLevelController)
                {
                    float playerSize = (playerLevelController.CurrentLevel * playerLevelController.LevelUpFactor * LevelZoomMultiplier) + 1;
                    LockSettings.PositionOffset = basePositionOffset * playerSize; 
                }

                // Follow Position
                if (MainSettings.FollowTarget)
                {
                    var x = LockSettings.Position.X ? Target.position.x : transform.position.x;
                    var y = LockSettings.Position.Y ? Target.position.y : transform.position.y;
                    var z = LockSettings.Position.Z ? Target.position.z : transform.position.z;

                    var targetPosition = new Vector3(x, y, z) + LockSettings.PositionOffset;

                    transform.position = Vector3.MoveTowards(transform.position, targetPosition, Time.deltaTime * MainSettings.FollowSpeed);
                }

                // Follow Rotation
                if (MainSettings.LookAtTarget)
                {
                    var dir = (Target.position - transform.position) + LockSettings.RotationOffset;

                    dir = dir.normalized;

                    var lookDirection = Quaternion.LookRotation(dir);

                    // Rotate towards lookDirection
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, lookDirection, MainSettings.RotationSpeed * Time.deltaTime);
                }
            }
        }

        #endregion

        #region SUB CLASSES

        [System.Serializable]
        public class MainSettingsClass
        {
            public float FollowSpeed = 3;
            public float RotationSpeed = 360f;
            public bool FollowTarget = true;
            public bool LookAtTarget = true;
        }

        [System.Serializable]
        public class LockCameraClass
        {
            public Axis Position;
            public Vector3 PositionOffset;
            public Axis Rotation;
            public Vector3 RotationOffset;

            [System.Serializable]
            public class Axis
            {
                public bool X = true;
                public bool Y = true;
                public bool Z = true;
            }
        }

        #endregion
    }
}
