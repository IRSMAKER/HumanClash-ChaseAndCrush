using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
	public class IdentityBase : MonoBehaviour
	{
		[HumanClashIdentity, SerializeField] private string identity;
		[HumanClashIdentity] public string Name { get { return identity; } set { identity = value; } }
	} 
}
