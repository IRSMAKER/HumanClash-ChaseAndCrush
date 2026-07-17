using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    [CreateAssetMenu(fileName = "Collectable Settings", menuName = "Human Clash/Create Collectable Settings")]
    public class CollectablesSettingsSO : ScriptableObject
    {
        // Coins Settings
        public int CoinsCountPerCollect = 1;

        // Sprint Settings
        public int SprintDuration = 3;

        // Review Settings
        public int GemsCountPerReview = 3;
    }
}
