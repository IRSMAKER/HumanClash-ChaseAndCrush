using UnityEngine;

public class TerrainTransparencyController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;      // assign your player here
    [SerializeField] private LayerMask terrainMask; // set to Terrain layer
    [SerializeField] private Material terrainMaterial;

    [Header("Transparency Settings")]
    [Range(0f, 1f)] public float transparentAlpha = 0.3f;
    public float fadeSpeed = 5f;

    private float currentAlpha = 1f;

    void Update()
    {
        if (!player || !terrainMaterial) return;

        // Cast a ray from camera to player
        Vector3 dir = player.position - transform.position;
        Ray ray = new Ray(transform.position, dir);

        if (Physics.Raycast(ray, out RaycastHit hit, dir.magnitude, terrainMask))
        {
            // Terrain blocks view → fade to transparent
            currentAlpha = Mathf.Lerp(currentAlpha, transparentAlpha, Time.deltaTime * fadeSpeed);
        }
        else
        {
            // No obstruction → fade back to solid
            currentAlpha = Mathf.Lerp(currentAlpha, 1f, Time.deltaTime * fadeSpeed);
        }

        // Apply to terrain material
        Color col = terrainMaterial.color;
        col.a = currentAlpha;
        terrainMaterial.color = col;
    }
}
