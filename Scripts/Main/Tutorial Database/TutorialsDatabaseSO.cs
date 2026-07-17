using System.Collections.Generic;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    [CreateAssetMenu(fileName = "Tutorials List", menuName = "Human Clash/Create Tutorials Database")]
    public class TutorialsDatabaseSO : ScriptableObject
    {
        [NonReorderable]
        public List<string> Names = new List<string>();
    }
}


