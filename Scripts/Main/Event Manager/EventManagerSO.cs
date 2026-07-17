using System.Collections.Generic;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    [CreateAssetMenu(fileName = "Events List", menuName = "Human Clash/Create Events List")]
    public class EventManagerSO : ScriptableObject
    {
        [NonReorderable]
        public List<string> Names = new List<string>();
    }
}
