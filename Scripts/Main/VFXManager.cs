using PixelForgeStudiosSMCPVTLTDPK;
using UnityEngine;

public class VFXManager : MonoBehaviour
{
    #region VARIABLES

    [SerializeField] private VFXClass[] VFXClasses;

    private static VFXManager _instance;

    #endregion

    #region PROPERTIES

    public static VFXManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<VFXManager>();
            }
            return _instance;
        }
    }

    #endregion

    #region INITIALIZATION

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    #endregion

    #region MAIN METHODS

    public static void SpawnVFX(GameObject linkedObject)
    {
        if (!Instance) return;

        var Identity = linkedObject.GetComponent<IdentityBase>();
        if (Identity)
        {
            for (int i = 0; i < Instance.VFXClasses.Length; i++)
            {
                if (Instance.VFXClasses[i].linkedIdentity == Identity.Name)
                {
                    var spawnedObject = Instantiate(Instance.VFXClasses[i].VFXPrefab, linkedObject.transform.position, linkedObject.transform.rotation);
                    spawnedObject.transform.SetParent(Instance.transform);

                    if (Instance.VFXClasses[i].destroyWithDelay)
                    {
                        Destroy(spawnedObject, Instance.VFXClasses[i].destroyAfter); 
                    }

                    return;
                }
            } 
        }
    }

    public static void SpawnVFX(string linkedIdentity, Vector3 position, Quaternion quaternion)
    {
        if (!Instance) return;

        for (int i = 0; i < Instance.VFXClasses.Length; i++)
        {
            if (Instance.VFXClasses[i].linkedIdentity == linkedIdentity)
            {
                var spawnedObject = Instantiate(Instance.VFXClasses[i].VFXPrefab, position, quaternion);
                spawnedObject.transform.SetParent(Instance.transform);

                if (Instance.VFXClasses[i].destroyWithDelay)
                {
                    Destroy(spawnedObject, Instance.VFXClasses[i].destroyAfter); 
                }

                return;
            }
        }
    }

    #endregion

    #region SUB CLASSES

    [System.Serializable]
    public class VFXClass
    {
        [HumanClashIdentity] public string linkedIdentity;
        public GameObject VFXPrefab;
        public bool destroyWithDelay = true;
        public float destroyAfter = 3f;
    }

    #endregion
}
