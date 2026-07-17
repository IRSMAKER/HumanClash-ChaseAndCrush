using System.Collections;
using System.Collections.Generic;
using UMA;
using UnityEngine;
using UnityEngine.Events;
using Random = UnityEngine.Random;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class RandomUMASpawnerModule : MonoBehaviour
    {
        #region VARIABLES


        [Header("EVENTS")]
        [HumanClashEvent, SerializeField] private string GameStartEvent;
        [HumanClashEvent, SerializeField] private string GameWinEvent;

        [Header("REFERENCES")]
        [SerializeField] private RandomUMAGeneratorModule UMARandomizer;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private List<GameObject> SpawnObjects = new();

        [SerializeField] private SettingsClass Settings = new SettingsClass();

        public UnityEvent OnSpawningEnd = new UnityEvent();
        private bool spawned = false;

        #endregion

        #region PROPERTIES

        public int InitialSpawnLevel
        {
            get
            {
                return Settings.InitialSpawnLevel;
            }
            set
            {
                Settings.InitialSpawnLevel = value;
            }
        }

        public int RepeatSpawnCount
        {
            get
            {
                return Settings.RepeatSpawnCount;
            }
            set
            {
                Settings.RepeatSpawnCount = value;
            }
        }

        public float SpawnRadius
        {
            get
            {
                return Settings.spawnRadius;
            }
            set
            {
                Settings.spawnRadius = value;
            }
        }

        public UtilityManager.ShapeEnum SpawnShape
        {
            get
            {
                return Settings.SpawnShape;
            }
            set
            {
                Settings.SpawnShape = value;
            }
        }

        public Transform SpawnPoint
        {
            get { return spawnPoint; }
        }

        #endregion

        #region INITIALIZATION

        private void Start()
        {
            if (Settings.SpawnOnStart)
            {
                SpawnAllObjects();
            }
        }

        private void OnEnable()
        {
            EventManager.AddListener(GameStartEvent, SpawnAllObjects);
            EventManager.AddListener(GameWinEvent, DeactivateObjects);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(GameStartEvent, SpawnAllObjects);
            EventManager.RemoveListener(GameWinEvent, DeactivateObjects);
        }

        #endregion

        #region SPAWNING METHODS

        private void SpawnAllObjects()
        {
            if (!spawned)
            {
                StartCoroutine(SpawnAllObject());

                spawned = true;
            }
        }

        private IEnumerator SpawnAllObject()
        {
            yield return new WaitForSecondsRealtime(0.5f);

            for (int i = 0; i < Settings.RepeatSpawnCount; i++)
            {
                if (UMARandomizer)
                {
                    var position = GetSpawnPosition(i);
                    var rotation = GetRandomRotation(transform.rotation);

                    yield return StartCoroutine(UMARandomizer.SpawnAndWaitForBuild(position, rotation));
                }
            }

            OnSpawningEnd?.Invoke();

            yield return new WaitForSecondsRealtime(3);
        }

        private Vector3 GetSpawnPosition(int index)
        {
            Vector3 spawnPos = Vector3.zero;

            switch (Settings.SpawnShape)
            {
                case UtilityManager.ShapeEnum.Circle:
                    // Calculate radians
                    float radians = 2 * Mathf.PI / Settings.RepeatSpawnCount * index;

                    // Get the vector direction
                    float vertical = Mathf.Sin(radians);
                    float horizontal = Mathf.Cos(radians);
                    Vector3 spawnDir = new Vector3(horizontal, 0, vertical);

                    // Calculate spawn position
                    float minRadius = Settings.spawnRadius * Settings.IgnoreSpawnRadiusPercentage; // 20% of the radius
                    float radius = Random.Range(minRadius, Settings.spawnRadius);
                    spawnPos = spawnPoint.position + (spawnDir * radius);
                    break;
                case UtilityManager.ShapeEnum.Square:
                    var Radius = Settings.spawnRadius / 2;
                    var minOffset = Radius * Settings.IgnoreSpawnRadiusPercentage; // 20% of the radius

                    var XPos = Random.Range(-1, 1) < 0 ? Random.Range(-Radius, -minOffset) : Random.Range(minOffset, Radius);
                    var ZPos = Random.Range(-1, 1) < 0 ? Random.Range(-Radius, -minOffset) : Random.Range(minOffset, Radius);

                    // Calculate spawn position
                    spawnPos = spawnPoint.position + new Vector3(XPos, 0, ZPos);
                    break;
                case UtilityManager.ShapeEnum.Sphere:
                    float minSphereRadius = Settings.spawnRadius * Settings.IgnoreSpawnRadiusPercentage; // 20% of the radius
                    float sphereRadius = Random.Range(minSphereRadius, Settings.spawnRadius);
                    spawnPos = spawnPoint.position + (Random.onUnitSphere * sphereRadius);
                    break;
                case UtilityManager.ShapeEnum.Box:
                    var boxRadius = Settings.spawnRadius / 2;
                    var minBoxOffset = boxRadius * Settings.IgnoreSpawnRadiusPercentage; // 20% of the radius

                    var boxXPos = Random.Range(-boxRadius, -minBoxOffset) > 0 ? Random.Range(-boxRadius, -minBoxOffset) : Random.Range(minBoxOffset, boxRadius);
                    var boxYPos = Random.Range(-boxRadius, -minBoxOffset) > 0 ? Random.Range(-boxRadius, -minBoxOffset) : Random.Range(minBoxOffset, boxRadius);
                    var boxZPos = Random.Range(-boxRadius, -minBoxOffset) > 0 ? Random.Range(-boxRadius, -minBoxOffset) : Random.Range(minBoxOffset, boxRadius);

                    // Calculate spawn position
                    spawnPos = spawnPoint.position + new Vector3(boxXPos, boxYPos, boxZPos);
                    break;
            }

            return spawnPos;
        }

        private Quaternion GetRandomRotation(Quaternion src)
        {
            Vector3 Euler = src.eulerAngles;
            return Quaternion.Euler(Euler.x, Random.Range(0.0f, 359.9f), Euler.z);
        }

        public void AddGeneratedAvatar(GameObject parent, GameObject generatedObject)
        {
            if (generatedObject)
            {
                // Update Player Level
                var levelComponent = generatedObject.GetComponent<LevelControllerModule>();
                if (levelComponent)
                {
                    levelComponent.LevelUp(Settings.InitialSpawnLevel);
                }

                SpawnObjects.Add(generatedObject);
            }
        }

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

        #region REMOVING SETUP

        public void RefreshEnemyList()
        {
            for (int i = SpawnObjects.Count-1; i > -1; i--)
            {
                if (SpawnObjects[i] == null)
                {
                    SpawnObjects.RemoveAt(i);
                }
            }
        }

        public void RemoveObject(GameObject obj)
        {
            SpawnObjects.Remove(obj);

            // Check if all players are destroyed
            if (SpawnObjects.Count == 0)
            {
                EventManager.TriggerEvent(GameWinEvent);
            }
        }

        #endregion

        #region SUB CLASSES

        [System.Serializable]
        public class SettingsClass
        {
            [Header("MAIN SETTINGS")]
            public bool SpawnOnStart = true;
            public float spawnRadius = 10f;
            public int RepeatSpawnCount = 10;
            public int InitialSpawnLevel = 1;
            [Range(0f, 1)]
            public float IgnoreSpawnRadiusPercentage = 0.2f;
            public UtilityManager.ShapeEnum SpawnShape = UtilityManager.ShapeEnum.Square;
        }

        #endregion
    }
}
