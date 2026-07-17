using PixelForgeStudiosSMCPVTLTDPK;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class RandomSpawnerModule : MonoBehaviour
    {
        #region VARIABLES

        [Header("MAIN SETTINGS")]
        [SerializeField] private bool SpawnOnStart = true;
        [SerializeField] private float spawnRadius = 10f;
        [SerializeField] private int repeatSpawnCount = 10;
        [SerializeField] private UtilityManager.BoundaryShape spawnShape = UtilityManager.BoundaryShape.Square;

        [Header("CUSTOM SETTINGS")]
        [SerializeField] private bool SpawnOnTotalArea;
        [SerializeField] private float SpawnStepPrecentage = 5f;

        [Header("EVENTS")]
        [HumanClashEvent, SerializeField] private string GameStartEvent;

        [Header("REFERENCES")]
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private List<GameObject> SpawnObjects = new();

        private bool spawned = false;

        #endregion

        #region PROPERTIES

        public int RepeatSpawnCount
        {
            get
            {
                return repeatSpawnCount;
            }
            set
            {
                repeatSpawnCount = value;
            }
        }

        public float SpawnRadius
        {
            get
            {
                return spawnRadius;
            }
            set
            {
                spawnRadius = value;
            }
        }

        public UtilityManager.BoundaryShape SpawnShape
        {
            get
            {
                return spawnShape;
            }
            set
            {
                spawnShape = value;
            }
        }

        private GameObject RandomSpawnObject
        {
            get
            {
                if (SpawnObjects.Count > 0)
                {
                    return SpawnObjects[Random.Range(0, SpawnObjects.Count - 1)];
                }

                return null;
            }
        }

        private int TotalSpawnCounts
        {
            get
            {
                if (SpawnOnTotalArea)
                {
                    switch (SpawnShape)
                    {
                        case UtilityManager.BoundaryShape.Circular:

                            return (int)((2 * Mathf.PI * spawnRadius) / SpawnDistance);

                        case UtilityManager.BoundaryShape.Square:

                            return (int)(spawnRadius / SpawnDistance * 2);

                        default:

                            return RepeatSpawnCount;
                    }
                }

                return RepeatSpawnCount;
            }
        }

        private float SpawnDistance
        {
            get
            {
                return SpawnRadius * SpawnStepPrecentage / 100f;
            }
        }

        private float SpawnDistanceRandom
        {
            get
            {
                return Random.Range(0, spawnRadius * SpawnStepPrecentage / 100f);
            }
        }

        private Vector3 SpawnPosition
        {
            get
            {
                if (spawnPoint)
                {
                    return spawnPoint.position;
                }

                return transform.position;
            }
        }
        private Quaternion SpawnRotation
        {
            get
            {
                if (spawnPoint)
                {
                    return spawnPoint.rotation;
                }

                return transform.rotation;
            }
        }

        #endregion

        #region INITIALIZATION

        private void Start()
        {
            if (SpawnOnStart)
            {
                SpawnAllObject();
            }
        }

        private void OnEnable()
        {
            EventManager.AddListener(GameStartEvent, SpawnAllObject);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(GameStartEvent, SpawnAllObject);
        }

        #endregion

        #region SPAWNING METHODS

        private void SpawnAllObject()
        {
            if (!spawned)
            {
                switch (SpawnShape)
                {
                    case UtilityManager.BoundaryShape.Circular:

                        SpawnInCircle();

                        break;
                    case UtilityManager.BoundaryShape.Square:

                        SpawnInSquare();

                        break;
                    default:
                        break;
                }

                spawned = true;
            }
        }

        #region SUB METHODS

        private void SpawnInCircle()
        {
            for (int i = 0; i < TotalSpawnCounts; i++)
            {
                // Pick random angle (in radians)
                float angle = Random.Range(0f, 2f * Mathf.PI);

                // Pick random distance (sqrt for uniform distribution)
                float distance = Mathf.Sqrt(Random.value) * SpawnRadius;

                // Get direction from angle
                float x = Mathf.Cos(angle);
                float z = Mathf.Sin(angle);

                // Calculate spawn position inside the circle
                Vector3 spawnPos = SpawnPosition + new Vector3(x, 0, z) * distance;

                Instantiate(spawnPos);
            }
        }


        private void SpawnInSquare()
        {
            for (int i = 0; i < TotalSpawnCounts; i++)
            {
                var Radius = SpawnRadius / 2;

                var XPos = Random.Range(-Radius, Radius);
                var ZPos = Random.Range(-Radius, Radius);

                // Calculate spawn position
                Vector3 spawnPos = SpawnPosition + new Vector3(XPos, 0, ZPos);

                Instantiate(spawnPos);
            }
        }

        private void SpawnInSphere()
        {
            for (int i = 0; i < TotalSpawnCounts; i++)
            {
                // Calculate spawn position
                Vector3 spawnPos = Random.insideUnitSphere * SpawnRadius;

                Instantiate(spawnPos);
            }
        }

        private void SpawnInBox()
        {
            for (int i = 0; i < TotalSpawnCounts; i++)
            {
                var Radius = SpawnRadius / 2;

                var XPos = Random.Range(-Radius, Radius);
                var YPos = Random.Range(-Radius, Radius);
                var ZPos = Random.Range(-Radius, Radius);

                // Calculate spawn position
                Vector3 spawnPos = SpawnPosition + new Vector3(XPos, YPos, ZPos);

                Instantiate(spawnPos);
            }
        }

        #endregion

        #region INSTANTIATION

        private void Instantiate(Vector3 spawnPos)
        {
            GameObject enemy = Instantiate(RandomSpawnObject, spawnPos, Quaternion.identity);

            enemy.transform.Translate(new Vector3(0, enemy.transform.localScale.y / 2, 0));

            enemy.transform.SetParent(transform);
        }

        #endregion

        #endregion

        #region ACTIVATION AND DEACTIVATION

        public void ActivateObjects()
        {
            foreach (var obj in SpawnObjects)
            {
                obj.SetActive(true);
            }
        }

        public void DeactivateObjects()
        {
            foreach (var obj in SpawnObjects)
            {
                obj.SetActive(false);
            }
        }

        #endregion
    } 
}
