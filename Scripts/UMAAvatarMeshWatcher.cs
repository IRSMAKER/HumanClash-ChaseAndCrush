using System.Collections;
using UnityEngine;
using UMA.CharacterSystem;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    [RequireComponent(typeof(DynamicCharacterAvatar))]
    public class UMAAvatarMeshWatcher : MonoBehaviour
    {
        private DynamicCharacterAvatar avatar;
        private SkinnedMeshRenderer meshRenderer;
        private int rebuildRepeat = 5;

        private void Awake()
        {
            avatar = GetComponent<DynamicCharacterAvatar>();
        }

        private void OnEnable()
        {
            StartCoroutine(CheckMeshRoutine());
        }

        private IEnumerator CheckMeshRoutine()
        {
            // Wait a bit for UMA initialization
            yield return new WaitForSeconds(1f);

            while (true)
            {
                if (avatar == null || avatar.umaData == null)
                {
                    yield return new WaitForSeconds(0.5f);
                    continue;
                }

                meshRenderer = avatar.umaData.GetRenderer(0) as SkinnedMeshRenderer;

                // If mesh missing, rebuild once
                if (meshRenderer == null || meshRenderer.sharedMesh == null)
                {
                    if (rebuildRepeat > 0)
                    {
                        Debug.LogWarning($"[UMAAvatarMeshWatcher] Missing mesh on '{gameObject.name}'. Forcing rebuild...");
                        avatar.BuildCharacter(true);
                        rebuildRepeat--;
                    }
                }
                else
                {
                    Debug.Log($"[UMAAvatarMeshWatcher] Mesh successfully generated for '{gameObject.name}'. Stopping watcher.");
                    yield break; // Stop coroutine when mesh is ready
                }

                yield return new WaitForSeconds(1f);
            }
        }
    }

}