using System.Collections.Generic;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
	[CreateAssetMenu(fileName = "Identity List", menuName = "Human Clash/Create Identity List")]
	public class IdentityListSO : ScriptableObject
	{
        [NonReorderable]
        public List<string> identities = new List<string>();
	} 
}

