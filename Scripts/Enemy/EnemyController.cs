using System.Collections;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class EnemyController : MonoBehaviour
    {
        #region VARIABLES

        [Header("MAIN SETTINGS")]
        //[HumanClashIdentity] private string playerIdentity = "Player";
        [SerializeField] private float wanderRange = 10f;
        [SerializeField] private float targetChangeInterval = 5f;

        [Header("REFERENCES")]
        [SerializeField] private RigidbodyControllerModule rigidbodyController;

        private Vector3 targetPosition;
        private float timer = 0f;

        #endregion

        #region PROPERTIES

        private Transform CenterPoint
        {
            get
            {
                if (Manager.Instance)
                {
                    return Manager.Instance.SpawnerModule.SpawnPoint;
                }

                return transform;
            }
        }

        #endregion

        #region INITIALIZATION



        #endregion

        #region MAIN UPDATE

        void Update()
        {
            rigidbodyController.ForceMove();
            
            timer += Time.deltaTime;

            if (timer >= targetChangeInterval)
            {
                targetPosition = GetRandomPosition();
                SetTargetDirection();
                timer = 0f;
            }
        }

        Vector3 GetRandomPosition()
        {
            if (CenterPoint)
            {
                var X = CenterPoint.position.x + Random.Range(-wanderRange, wanderRange);
                var Y = CenterPoint.position.y;
                var Z = CenterPoint.position.z + Random.Range(-wanderRange, wanderRange);

                return transform.position + new Vector3(X, Y, Z); 
            }

            return Vector3.zero;
        }

        void SetTargetDirection()
        {
            Vector3 direction = (targetPosition - transform.position).normalized;
            rigidbodyController.SetTargetDir(direction);
        }

        #endregion
    }
}