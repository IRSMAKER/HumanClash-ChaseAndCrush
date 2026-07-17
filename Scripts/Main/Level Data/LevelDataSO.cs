using UnityEngine;
using static PixelForgeStudiosSMCPVTLTDPK.UtilityManager;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    [CreateAssetMenu(fileName = "New Level Data", menuName = "Create Level Data")]
    public class LevelDataSO : ScriptableObject
    {
        [Header("GROUND SETTINGS")]
        public Texture2D groundTexture;
        public BoundaryShape boundaryShape = BoundaryShape.Square;
        public float BoundryScale = 10f;
        public int npcStartingLevel = 1;

        [Header("SPAWNING SETTINGS")]
        public SpawnerClass NPCsSpawnerSettings = new SpawnerClass();
        public SpawnerClass CoinsSpawnerSettings = new SpawnerClass();
        public SpawnerClass HeartsSpawnerSettings = new SpawnerClass();
        public SpawnerClass SprintersSpawnerSettings = new SpawnerClass();
        public SpawnerClass BikesSpawnerSettings = new SpawnerClass();

        #region SUB CLASSES

        [System.Serializable]
        public class SpawnerClass
        {
            public float SpawnRadius = 10f;
            public int RepeatSpawnCount = 10;
        }

        #endregion
    } 
}