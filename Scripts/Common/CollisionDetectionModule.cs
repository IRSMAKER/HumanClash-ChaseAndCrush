using PixelForgeStudiosSMCPVTLTDPK;
using UnityEngine;

public class CollisionDetectionModule : MonoBehaviour
{
    #region VARIABLES

    [Header("IDENTITIES")]
    [HumanClashIdentity] public string FoodIdentity = "Food";
    [HumanClashIdentity] public string CoinIdentity = "Coin";
    [HumanClashIdentity] public string SprinterIdentity = "Sprinter";
    [HumanClashIdentity] public string WallIdentity = "Wall";
    [HumanClashIdentity] public string PlayerIdentity = "Player";
    [HumanClashIdentity] public string BikeIdentity = "Bike";

    [Header("REFERENCES")]
    [SerializeField] private RigidbodyControllerModule rigidbodyController;
    [SerializeField] private LevelControllerModule levelController;
    [SerializeField] private Transform RaycastPoint;

    private float maxCollisionDuration = 2;
    private float defaultMaxCollisionDuration;

    #endregion

    #region INITIALIZATION

    private void Start()
    {
        rigidbodyController = rigidbodyController ? rigidbodyController : GetComponent<RigidbodyControllerModule>();
        levelController = levelController ? levelController : GetComponent<LevelControllerModule>();

        defaultMaxCollisionDuration = maxCollisionDuration;
    }

    #endregion

    #region COLLISION SETUP

    private void OnCollisionEnter(Collision collision)
    {
        var identityBase = collision.transform.GetComponent<IdentityBase>();
        if (identityBase != null)
        {
            var isPlayer = this.gameObject == Manager.Instance.MainPlayer;
            if (isPlayer)
            {
                LevelManager.AddCollectable(identityBase.Name);
            }

            // Check for player
            if (identityBase.Name.Equals(PlayerIdentity))
            {
                if (Manager.Instance)
                {
                    gameObject.name.Show(collision.gameObject.name.ToString());
                    if (!collision.gameObject.CompareTag("Player"))
                        Manager.Instance.CheckPlayerDuelFight(gameObject, collision.gameObject);
                }
            }
            else
            // Check for wall
            if (identityBase.Name.Equals(WallIdentity))
            {
                rigidbodyController.BounceBack();
            }
            else
            // Check for Bike
            if (identityBase.Name.Equals(BikeIdentity))
            {
                if (!isPlayer)
                {
                    rigidbodyController.BounceBack(); 
                }

                maxCollisionDuration = defaultMaxCollisionDuration;
            }
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        var identityBase = collision.transform.GetComponent<IdentityBase>();
        if (identityBase != null)
        {
            // Check for Bike
            if (identityBase.Name.Equals(BikeIdentity))
            {
                if (maxCollisionDuration > Time.deltaTime)
                {
                    maxCollisionDuration -= Time.deltaTime;
                }
                else
                {
                    Destroy(identityBase.gameObject);
                }
            }
        }
    }

    #endregion

    #region TRIGGER SETUP

    private void OnTriggerEnter(Collider other)
    {
        var identityBase = other.transform.GetComponent<IdentityBase>();
        if (identityBase != null)
        {
            CollectIdentity(other.gameObject, identityBase.Name);
        }
    }

    #endregion

    #region COLLECTABLES

    private void CollectIdentity(GameObject gameObject, string identityName)
    {
        var identityBase = gameObject.GetComponent<IdentityBase>();
        if (identityBase != null && identityBase.Name.Equals(identityName))
        {
            var isPlayer = this.gameObject == Manager.Instance.MainPlayer;
            if (isPlayer)
            {
                LevelManager.AddCollectable(identityBase.Name);
            }

            // Check for food
            if (identityBase.Name.Equals(FoodIdentity))
            {
                // Destroy the other object
                CollectFood();

                DestroyCollectable(gameObject);
            }
            else
            // Check for Sprinter
            if (identityBase.Name.Equals(SprinterIdentity))
            {
                CollectSprinter();

                DestroyCollectable(gameObject);
            }
            else
            // Check for SprCoininter
            if (identityBase.Name.Equals(CoinIdentity))
            {
                CollectCoin(gameObject);

                DestroyCollectable(gameObject);
            }
        }
    }

    private void DestroyCollectable(GameObject gameObject)
    {
        if (gameObject.transform.parent)
        {
            var animator = gameObject.transform.parent.GetComponentInParent<AnimateObject>();
            if (animator)
            {
                Destroy(animator.gameObject);
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void CollectFood()
    {
        // Level up
        if (levelController)
        {
            levelController.LevelUp();
        }

        var isPlayer = this.gameObject == Manager.Instance.MainPlayer;
        if (isPlayer)
        {
            EventManager.TriggerEvent(Manager.OnHeartCollectedEvent);
        }
    }

    private void CollectSprinter()
    {
        // Dash
        rigidbodyController.Dash();

        var isPlayer = this.gameObject == Manager.Instance.MainPlayer;
        if (isPlayer)
        {
            EventManager.TriggerEvent(Manager.OnSprinterCollectedEvent);
        }
    }

    private void CollectCoin(GameObject Object)
    {
        // Call the Manager to collect coin
        Manager.Instance.CollectCoin(Object);

        var isPlayer = this.gameObject == Manager.Instance.MainPlayer;
        if (isPlayer)
        {
            EventManager.TriggerEvent(Manager.OnCoinCollectedEvent);
        }
    }

    #endregion
}
