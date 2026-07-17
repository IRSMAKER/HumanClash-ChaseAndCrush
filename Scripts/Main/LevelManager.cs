using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using static PixelForgeStudiosSMCPVTLTDPK.UtilityManager;

namespace PixelForgeStudiosSMCPVTLTDPK
{
	public class LevelManager : MonoBehaviour
	{
        #region VARIABLES

        [SerializeField] private GameplaySettingsSO GameplaySettings;

        [Header("GROUND REFERENCES")]
        [SerializeField] private Terrain terrain;
        [SerializeField] private float terrainDefaultSize = 200f;
        [SerializeField] private GameObject ground;
        [SerializeField] private Material groundMaterial;

        [Header("WALLS / HILLS")]
        [HumanClashIdentity] public string WallIdentity = "Wall";
        // --- Inner noise settings ---
        public float innerScale = 0.05f;   // smoother
        public float innerAmplitude = 0.05f; // ~5% of height

        // --- Outer noise settings ---
        public float outerScale = 0.1f;    // rougher
        public float outerAmplitude = 0.5f; // 50% of height
        public float circularWallThickness = 1f;

        // Fixed boundary height
        public float boundaryHeight = 0.6f;  // tweak this value (0.0–1.0)
        public float smoothRange = 5f;       // blend range in world units

        [Header("BOUNDARY SETTINGS")]
        public BoundaryShape boundaryDefaultShape = BoundaryShape.Circular;
        public float wallHeight = 50f;
        public float wallThickness = 2f;
        public int circularSegments = 64;
        [SerializeField] private GameObject boundaryParent;

        [Header("SPAWNING REFERENCES")]
        [SerializeField] private RandomUMASpawnerModule NPCSpawner;
        [SerializeField] private RandomSpawnerModule CoinsSpawner;
        [SerializeField] private RandomSpawnerModule HeartsSpawner;
        [SerializeField] private RandomSpawnerModule SprinterSpawner;
        [SerializeField] private RandomSpawnerModule BikeSpawner;

        [Header("TESTING")]
        public int TestLevel = 1;

        private LevelDataSO levelData;

        private static Dictionary<string, int> Collectables = new Dictionary<string, int>();

        private bool levelCompleted = false;
        private int playerKills = 0;
        private int collectedFood = 0;
        private int collectedCoins = 0;
        private int earnedScore = 0;

        #endregion

        #region PROPERTIES

        public Terrain ActiveTerrain
        {
            get
            {
                return terrain;
            }
        }

        public BoundaryShape boundaryShape
        {
            get
            {
                if (levelData != null)
                {
                    return levelData.boundaryShape;
                }
                else
                {
                    return boundaryDefaultShape;
                }
            }
        }

        private static LevelManager instance;

        public static LevelManager Instance
        {
            get
            {
                if (!instance)
                {
                    instance = FindFirstObjectByType<LevelManager>();
                }
                return instance;
            }
        }

        public RandomUMASpawnerModule NPCSpawnerModule
        {
            get
            {
                return NPCSpawner;
            }
        }

        public static int PlayerKills
        {
            get 
            {
                if (instance)
                {
                    return instance.playerKills;
                }

                return 0; 
            }
        }

        public static int CollectedFood
        {
            get 
            {
                if (instance)
                {
                    return instance.collectedFood;
                }

                return 0; 
            }
        }

        public static int CollectedCoins
        {
            get 
            {
                if (instance)
                {
                    return instance.collectedCoins;
                }

                return 0; 
            }
        }

        public static int EarnedScore
        {
            get 
            {
                if (instance)
                {
                    return instance.earnedScore;
                }

                return 0; 
            }
        }

        #endregion

        #region INITIALIZATION

        private void Awake()
        {
            GameplaySettings = GameplaySettings ? GameplaySettings : Resources.Load<GameplaySettingsSO>("Gameplay Settings");

            // Center the terrain
            if (terrain)
            {
                var terrainNetSize = Mathf.Abs(terrain.terrainData.size.x * 2);
                terrain.transform.position = new Vector3(-terrainNetSize / 2, terrain.transform.position.y, -terrainNetSize / 2);
            }

            if(terrainDefaultSize == 200f) Debug.Log("");
        }

        private void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            int levelNumber = PlayerPrefs.GetInt("LevelNumber", 1);

            if (PlayFabLogin.Instance)
            {
                levelNumber = PlayFabLogin.Instance.PlayerLevel;
            }

            levelData = Resources.Load<LevelDataSO>("LevelData/" + levelNumber);
        }

        private void OnEnable()
        {
            EventManager.AddListener(Manager.OnPlayerDataLoadedEvent, Initialize);
            EventManager.AddListener(Manager.OnPlayerDataLoadedEvent, GenerateLevel);
            EventManager.AddListener(Manager.OnLevelStartedEvent, SpawnEntities);
            EventManager.AddListener(Manager.OnGameWinEvent, LevelCompleted);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(Manager.OnPlayerDataLoadedEvent, Initialize);
            EventManager.RemoveListener(Manager.OnPlayerDataLoadedEvent, GenerateLevel);
            EventManager.RemoveListener(Manager.OnLevelStartedEvent, SpawnEntities);
            EventManager.RemoveListener(Manager.OnGameWinEvent, LevelCompleted);
        }

        #endregion

        #region MAIN METHODS

        [ContextMenu("Regenerate Level")]
        private void GenerateLevel()
        {
            Collectables.Clear();

            if (Application.isPlaying)
            {
                if (levelData == null)
                {
                    if (PlayFabLogin.Instance)
                    {
                        levelData = CreateLevelData(PlayFabLogin.Instance.PlayerLevel);
                    }
                }
            }
            else
            {
                if (levelData) DestroyImmediate(levelData);

                levelData = CreateLevelData(TestLevel);
            }

            ApplyLevelData();

            EventManager.TriggerEvent(Manager.OnLevelGeneratedEvent);

#if UNITY_EDITOR
            // Set the terrain dirty
            EditorUtility.SetDirty(terrain);
#endif
        }

        private LevelDataSO CreateLevelData(int level)
        {
            var data = ScriptableObject.CreateInstance<LevelDataSO>();

            float spawnRadiusOffset = 3f;

            // --- BASE VALUES ---
            data.groundTexture = GetRandomGroundTexture(level);
            data.BoundryScale = 10f + level;
            data.boundaryShape = (level % 2 == 0) ? BoundaryShape.Circular : BoundaryShape.Square;

            // --- MAX VALUES ---
            int maxNPCs = GameplaySettings ? GameplaySettings.maxNPCs : 50;
            int maxCoins = GameplaySettings ? GameplaySettings.maxCoins : 150;
            int maxHearts = GameplaySettings ? GameplaySettings.maxHearts : 300;
            int maxSprinters = GameplaySettings ? GameplaySettings.maxSprinters : 35;
            int maxBikes = GameplaySettings ? GameplaySettings.maxBikes : 25;

            // --- NPCs ---
            data.NPCsSpawnerSettings.RepeatSpawnCount = Mathf.Min(3 + (int)(level * 0.3f), maxNPCs);
            if(data.NPCsSpawnerSettings.RepeatSpawnCount < 3) data.NPCsSpawnerSettings.RepeatSpawnCount = 3;
            data.NPCsSpawnerSettings.SpawnRadius = data.BoundryScale - spawnRadiusOffset;
            data.npcStartingLevel = data.NPCsSpawnerSettings.RepeatSpawnCount-2;

            // --- Coins ---
            data.CoinsSpawnerSettings.RepeatSpawnCount = Mathf.Min(5 + (int)(level * 0.8f), maxCoins);
            data.CoinsSpawnerSettings.SpawnRadius = data.BoundryScale - spawnRadiusOffset;

            // --- Hearts ---
            data.HeartsSpawnerSettings.RepeatSpawnCount = Mathf.Min(10 + (int)(level * 2.5f), maxHearts);
            data.HeartsSpawnerSettings.SpawnRadius = data.BoundryScale - spawnRadiusOffset;

            // --- Sprinters ---
            int sprintersCount = level > 4 ? Mathf.Abs(2 * (level / 5)) : 0;
            data.SprintersSpawnerSettings.RepeatSpawnCount = Mathf.Min(sprintersCount, maxSprinters);
            data.SprintersSpawnerSettings.SpawnRadius = data.BoundryScale - spawnRadiusOffset;

            // --- Bikes ---
            int bikesCount = level > 4 ? Mathf.Abs(level / 5) : 0;
            data.BikesSpawnerSettings.RepeatSpawnCount = Mathf.Min(bikesCount, maxBikes);
            data.BikesSpawnerSettings.SpawnRadius = data.BoundryScale - spawnRadiusOffset;

            return data;
        }

        private void ApplyLevelData()
        {
            if (!terrain || levelData == null) return;

            var terrainNetSize = levelData.BoundryScale * 5;

            if (groundMaterial)
            {
                groundMaterial.mainTextureScale = new Vector2(terrainNetSize, terrainNetSize);
            }

            // Terrain texture
            if (levelData.groundTexture != null)
            {
                Debug.Log("Ground texture: " + levelData.groundTexture.name);
                var terrainLayers = terrain.terrainData.terrainLayers;
                if (terrainLayers.Length > 0)
                {
                    Debug.Log("Updating terrain layer 0");
                    terrainLayers[0].diffuseTexture = levelData.groundTexture;
                    terrain.terrainData.terrainLayers = terrainLayers;
                    // terrain.terrainData.SetTerrainLayersRegisterUndo(terrainLayers, "Update Terrain Layer");
                }
                else
                {
                    // Terrain texture
                    if (levelData.groundTexture != null)
                    {
                        terrain.materialTemplate.mainTexture = levelData.groundTexture;
                        terrain.materialTemplate.mainTextureScale = new Vector2(terrainNetSize/2, terrainNetSize/2); // adjust tiling size as needed
                    }
                }
            }
            else
            {
                Debug.LogError("Ground texture is null");
            }

            // Ground setup
            if (ground)
            {
                ground.transform.localScale = new Vector3(levelData.BoundryScale, 1, levelData.BoundryScale);
            }

            // Hills
            GenerateTerrain(levelData.BoundryScale);
        }

        private void GenerateTerrain(float boundaryScale)
        {
            if (!terrain) return;

            var terrainNetSize = boundaryScale * 5;

            terrain.terrainData.size = new Vector3(terrainNetSize, terrain.terrainData.size.y, terrainNetSize);
            terrain.transform.position = new Vector3(-terrainNetSize / 2, terrain.transform.position.y, -terrainNetSize / 2);

            TerrainData data = terrain.terrainData;
            int res = data.heightmapResolution;
            float[,] heights = new float[res, res];

            // Terrain dimensions
            float width = data.size.x;
            float length = data.size.z;

            // Center of the map
            Vector2 center = new Vector2(width / 2f, length / 2f);

            // Playable radius (circular) or half-size (square)
            float playableRadius = boundaryShape == BoundaryShape.Circular ? boundaryScale : 0f;
            float halfSize = boundaryShape == BoundaryShape.Square ? boundaryScale : 0f;

            for (int x = 0; x < res; x++)
            {
                for (int z = 0; z < res; z++)
                {
                    // World position of this point
                    float worldX = (x / (float)(res - 1)) * width;
                    float worldZ = (z / (float)(res - 1)) * length;
                    Vector2 pos = new Vector2(worldX, worldZ);

                    bool insidePlayable = false;
                    float dist = 0f;

                    if (boundaryShape == BoundaryShape.Circular)
                    {
                        dist = Vector2.Distance(pos, center);
                        insidePlayable = dist <= playableRadius;
                    }
                    else if (boundaryShape == BoundaryShape.Square)
                    {
                        float dx = Mathf.Abs(worldX - center.x);
                        float dz = Mathf.Abs(worldZ - center.y);
                        dist = Mathf.Max(dx - halfSize, dz - halfSize); // distance outside square
                        insidePlayable = dx <= halfSize && dz <= halfSize;
                    }

                    float heightValue;

                    if (insidePlayable)
                    {
                        // --- Inner area noise ---
                        float nx = worldX * innerScale;
                        float nz = worldZ * innerScale;
                        heightValue = Mathf.PerlinNoise(nx, nz) * innerAmplitude;
                    }
                    else
                    {
                        // --- Outer area noise ---
                        float nx = worldX * outerScale;
                        float nz = worldZ * outerScale;
                        heightValue = Mathf.PerlinNoise(nx, nz) * outerAmplitude;
                    }

                    // === Force boundary ring height ===
                    float boundaryDist = 0f;
                    if (boundaryShape == BoundaryShape.Circular)
                        boundaryDist = Mathf.Abs(dist - playableRadius);
                    else
                        boundaryDist = Mathf.Abs(dist); // distance from square edge

                    if (boundaryDist <= smoothRange)
                    {
                        float t = Mathf.Clamp01(boundaryDist / smoothRange);
                        heightValue = Mathf.Lerp(boundaryHeight, heightValue, t);
                    }

                    heights[z, x] = heightValue;
                }
            }

            data.SetHeights(0, 0, heights);

            // === Generate Boundaries ===
            GenerateBoundary(boundaryScale);
        }

        private void GenerateBoundary(float boundaryScale)
        {
            if (boundaryParent)
            {
                if (!Application.isPlaying)
                {
                    #if UNITY_EDITOR
                    DestroyImmediate(boundaryParent);
                    #endif
                }
                else
                {
                    Destroy(boundaryParent);
                } 
            }

            boundaryParent = new GameObject("BoundaryWalls");
            boundaryParent.transform.parent = transform;
            boundaryParent.transform.localPosition = new Vector3(boundaryParent.transform.localPosition.x, 0, boundaryParent.transform.localPosition.z);


            if (boundaryShape == BoundaryShape.Circular)
                GenerateCircularBoundary(boundaryScale);
            else
                GenerateSquareBoundary(boundaryScale);
        }

        // -------------------------------
        // 🔹 CIRCULAR BOUNDARY (Mesh Ring)
        // -------------------------------

        private void GenerateCircularBoundary(float boundaryScale)
        {
            float innerRadius = boundaryScale;                     // Playable area
            float outerRadius = boundaryScale + circularWallThickness; // Wall extends outward

            GameObject boundary = new GameObject("CircularBoundary");
            boundary.transform.parent = boundaryParent.transform;
            boundary.transform.localPosition = new Vector3(boundary.transform.localPosition.x, 0, boundary.transform.localPosition.z);

            MeshFilter mf = boundary.AddComponent<MeshFilter>();
            MeshCollider mc = boundary.AddComponent<MeshCollider>();
            IdentityBase id = boundary.AddComponent<IdentityBase>();
            id.Name = WallIdentity;

            Mesh mesh = new Mesh();

            Vector3[] vertices = new Vector3[circularSegments * 8]; // inner + outer
            int[] triangles = new int[circularSegments * 12];       // 6 for outer, 6 for inner

            for (int i = 0; i < circularSegments; i++)
            {
                float angle0 = i * Mathf.PI * 2f / circularSegments;
                float angle1 = (i + 1) * Mathf.PI * 2f / circularSegments;

                // Outer ring
                Vector3 o0 = new Vector3(Mathf.Cos(angle0) * outerRadius, 0, Mathf.Sin(angle0) * outerRadius);
                Vector3 o1 = new Vector3(Mathf.Cos(angle1) * outerRadius, 0, Mathf.Sin(angle1) * outerRadius);
                Vector3 o0Top = o0 + Vector3.up * wallHeight;
                Vector3 o1Top = o1 + Vector3.up * wallHeight;

                // Inner ring
                Vector3 i0 = new Vector3(Mathf.Cos(angle0) * innerRadius, 0, Mathf.Sin(angle0) * innerRadius);
                Vector3 i1 = new Vector3(Mathf.Cos(angle1) * innerRadius, 0, Mathf.Sin(angle1) * innerRadius);
                Vector3 i0Top = i0 + Vector3.up * wallHeight;
                Vector3 i1Top = i1 + Vector3.up * wallHeight;

                int vIndex = i * 8;

                // Outer wall verts
                vertices[vIndex + 0] = o0;
                vertices[vIndex + 1] = o1;
                vertices[vIndex + 2] = o0Top;
                vertices[vIndex + 3] = o1Top;

                // Inner wall verts
                vertices[vIndex + 4] = i0;
                vertices[vIndex + 5] = i1;
                vertices[vIndex + 6] = i0Top;
                vertices[vIndex + 7] = i1Top;

                int tIndex = i * 12;

                // Outer wall
                triangles[tIndex + 0] = vIndex + 0;
                triangles[tIndex + 1] = vIndex + 2;
                triangles[tIndex + 2] = vIndex + 1;

                triangles[tIndex + 3] = vIndex + 2;
                triangles[tIndex + 4] = vIndex + 3;
                triangles[tIndex + 5] = vIndex + 1;

                // Inner wall (flip order to face inward)
                triangles[tIndex + 6] = vIndex + 4;
                triangles[tIndex + 7] = vIndex + 5;
                triangles[tIndex + 8] = vIndex + 6;

                triangles[tIndex + 9] = vIndex + 6;
                triangles[tIndex + 10] = vIndex + 5;
                triangles[tIndex + 11] = vIndex + 7;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();

            mf.mesh = mesh;
            mc.sharedMesh = mesh;
            mc.convex = false; // Must stay non-convex for hollow walls
        }

        // -------------------------------
        // 🔹 SQUARE BOUNDARY (Box Walls)
        // -------------------------------
        private void GenerateSquareBoundary(float boundaryScale)
        {
            float playableHalf = boundaryScale;

            CreateWall(new Vector3(0, wallHeight / 2, playableHalf), new Vector3(playableHalf * 2, wallHeight, wallThickness)); // North
            CreateWall(new Vector3(0, wallHeight / 2, -playableHalf), new Vector3(playableHalf * 2, wallHeight, wallThickness)); // South
            CreateWall(new Vector3(playableHalf, wallHeight / 2, 0), new Vector3(wallThickness, wallHeight, playableHalf * 2)); // East
            CreateWall(new Vector3(-playableHalf, wallHeight / 2, 0), new Vector3(wallThickness, wallHeight, playableHalf * 2)); // West
        }

        private void SpawnEntities()
        {
            // --- SPAWNERS ---
            if (NPCSpawner)
            {
                NPCSpawner.RepeatSpawnCount = levelData.NPCsSpawnerSettings.RepeatSpawnCount;
                NPCSpawner.SpawnRadius = levelData.NPCsSpawnerSettings.SpawnRadius;
                NPCSpawner.InitialSpawnLevel = levelData.npcStartingLevel;

                // Align spawner position to terrain
                NPCSpawner.transform.position = GetGroundPosition(NPCSpawner.transform.position, terrain);
            }

            if (CoinsSpawner)
            {
                CoinsSpawner.RepeatSpawnCount = levelData.CoinsSpawnerSettings.RepeatSpawnCount;
                CoinsSpawner.SpawnRadius = levelData.CoinsSpawnerSettings.SpawnRadius;
                CoinsSpawner.SpawnShape = levelData.boundaryShape;

                CoinsSpawner.transform.position = GetGroundPosition(CoinsSpawner.transform.position, terrain);
            }

            if (HeartsSpawner)
            {
                HeartsSpawner.RepeatSpawnCount = levelData.HeartsSpawnerSettings.RepeatSpawnCount;
                HeartsSpawner.SpawnRadius = levelData.HeartsSpawnerSettings.SpawnRadius;
                HeartsSpawner.SpawnShape = levelData.boundaryShape;

                HeartsSpawner.transform.position = GetGroundPosition(HeartsSpawner.transform.position, terrain);
            }

            if (SprinterSpawner)
            {
                SprinterSpawner.RepeatSpawnCount = levelData.SprintersSpawnerSettings.RepeatSpawnCount;
                SprinterSpawner.SpawnRadius = levelData.SprintersSpawnerSettings.SpawnRadius;
                SprinterSpawner.SpawnShape = levelData.boundaryShape;

                SprinterSpawner.transform.position = GetGroundPosition(SprinterSpawner.transform.position, terrain);
            }

            if (BikeSpawner)
            {
                BikeSpawner.RepeatSpawnCount = levelData.BikesSpawnerSettings.RepeatSpawnCount;
                BikeSpawner.SpawnRadius = levelData.BikesSpawnerSettings.SpawnRadius;
                BikeSpawner.SpawnShape = levelData.boundaryShape;

                BikeSpawner.transform.position = GetGroundPosition(BikeSpawner.transform.position, terrain);
            }
        }

        private void CreateWall(Vector3 pos, Vector3 scale)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.transform.parent = boundaryParent.transform;
            wall.transform.localPosition = pos;
            wall.transform.localScale = scale;

            // Destroy the mesh renderer so we don't see the walls
            if (boundaryParent)
            {
                if (!Application.isPlaying)
                {
#if UNITY_EDITOR
                    DestroyImmediate(wall.GetComponent<MeshRenderer>());
#endif
                }
                else
                {
                    Destroy(wall.GetComponent<MeshRenderer>());
                } 
            }

            IdentityBase id = wall.AddComponent<IdentityBase>();
            id.Name = WallIdentity;
        }

        private Texture2D GetRandomGroundTexture(int level)
        {
            if (GameplaySettings)
            {
                // Seed random generator with currentLevel so result is fixed per level
                System.Random rng = new System.Random(level);

                // Pick a random index deterministically
                int index = rng.Next(0, GameplaySettings.groundTextures.Length - 1);

                return GameplaySettings.groundTextures[index];
            }

            return null;
        }

        private Vector3 GetGroundPosition(Vector3 position, Terrain terrain)
        {
            if (!terrain) return position;

            // Sample terrain height at the given position (world space)
            float y = terrain.SampleHeight(position) + terrain.transform.position.y;

            // Return updated position
            return new Vector3(position.x, y, position.z);
        }

        private void LevelCompleted()
        {
            if (!levelCompleted)
            {
                // Calculate score based on collectables
                earnedScore = 0;

                foreach (var collectable in Collectables)
                {
                    if (collectable.Key == "Player")
                    {
                        playerKills += collectable.Value;

                        earnedScore += collectable.Value * GameplaySettings.perKillScore;
                    }
                    else if (collectable.Key == "Food")
                    {
                        collectedFood += collectable.Value;

                        earnedScore += collectable.Value * GameplaySettings.perHeartScore;
                    }
                    else if (collectable.Key == "Coin")
                    {
                        earnedScore += collectable.Value;

                        collectedCoins += collectable.Value;
                    }
                }

                // Save Player Level
                if (DatabaseManager.Instance)
                {
                    DatabaseManager.Instance.SetPlayerLevel(PlayFabLogin.Instance.PlayerLevel + 1);
                    DatabaseManager.Instance.AddPlayerCoins(collectedCoins);

                    // Skip score addition if player was revived
                    if (!Manager.PlayerRevived)
                    {
                        DatabaseManager.Instance.AddPlayerScore(earnedScore); 
                    }

                    DatabaseManager.Instance.SavePlayerData(false, false);
                }

                EventManager.TriggerEvent(Manager.OnLevelCompletedEvent);

                levelCompleted = true;
            }
        }

        #endregion

        #region COLLECTABLES

        public static void AddCollectable(string collectableType, int amount = 1)
        {
            if (Collectables.ContainsKey(collectableType))
            {
                Collectables[collectableType] += amount;
            }
            else
            {
                Collectables[collectableType] = amount;
            }
        }

        #endregion
    }
}
