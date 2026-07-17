using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Control collider component with different methods available
/// </summary>
public class Gen_ColliderController : MonoBehaviour
{
    #region VARIABLES

    [SerializeField] private bool DisableColliderOnStart;

    #endregion
    #region INITIALIZATION

    private IEnumerator Start()
    {
        if (DisableColliderOnStart)
        {
            var collider = GetComponent<Collider>();
            while (!collider)
            {
                yield return 0;

                collider = GetComponent<Collider>();
            }

            collider.enabled = false;
        }
    }

    #endregion

    #region METHODS

    /// <summary>
    /// Enables or disables the collider attached to this componenet gameObject.
    /// </summary>
    /// <param name="enable"></param>
    public void EnableOrDisableCollider(bool enable)
    {
        var collider = GetComponent<Collider>();
        if (collider)
        {
            collider.enabled = enable;
        }
    }

    #endregion
}
