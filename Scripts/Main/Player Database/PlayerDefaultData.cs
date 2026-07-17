using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    [CreateAssetMenu(fileName = "Player Database", menuName = "Human Clash/Create Player Database")]
    public class PlayerDefaultData : ScriptableObject
    {
        public Sprite[] ProfileIcons = new Sprite[]{};
        public int InitialLevel = 1;
        public int InitialCoins = 50;
        public int InitialGems = 10;
        public int InitialScore = 0;
    }
}
