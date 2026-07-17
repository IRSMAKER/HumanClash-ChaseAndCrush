using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    [CreateAssetMenu(fileName = "Gameplay Settings", menuName = "Human Clash/Create Gameplay Settings")]
    public class GameplaySettingsSO : ScriptableObject
    {
        // LEVEL SETTINGS
        public int maxNPCs = 50;
        public int maxCoins = 150;
        public int maxHearts = 300;
        public int maxSprinters = 35;
        public int maxBikes = 25;

        // PLAYER LEVEL UP SETTINGS
        public float ScaleUpFactor = 0.1f;
        public float SpeedUpFactor = 0.1f;
        public AnimationCurve ScaleUpAnimationCurve = new AnimationCurve();

        // SCORE SETTINGS
        public int perHeartScore = 5;
        public int perKillScore = 10;

        // GROUND TEXTURES
        public Texture2D[] groundTextures;

        [Header("ENEMY SETTINGS")]
        public string[] EnemyBoyNames = new string[]
        {
            "Liam",
            "Noah",
            "Oliver",
            "Elijah",
            "James",
            "William",
            "Benjamin",
            "Lucas",
            "Henry",
            "Alexander",
            "Mason",
            "Michael",
            "Ethan",
            "Daniel",
            "Jacob",
            "Logan",
            "Jackson",
            "Levi",
            "Sebastian",
            "Mateo"
        };
        public string[] EnemyGirlNames = new string[]
        {
            "Olivia",
            "Emma",
            "Ava",
            "Sophia",
            "Isabella",
            "Charlotte",
            "Amelia",
            "Mia",
            "Harper",
            "Evelyn",
            "Abigail",
            "Emily",
            "Ella",
            "Elizabeth",
            "Camila",
            "Luna",
            "Sofia",
            "Avery",
            "Mila",
            "Aria"
        };
    }
}
