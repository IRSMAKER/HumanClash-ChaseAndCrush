using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FrontierCommon
{
    /// <summary>
    /// Activate or Deactivate object in the scene.
    /// </summary>
    public class Gen_GameObjectsIO : MonoBehaviour
    {
        #region VARIABLES

        public GameObject[] Targets;

        #endregion

        #region IO

        /// <summary>
        /// Activate all objects in the Targets list.
        /// </summary>
        public void Activate()
        {
            foreach (var target in Targets)
            {
                target.SetActive(true);
            }
        }
        
        /// <summary>
        /// Deactivate all objects in the Targets list.
        /// </summary>
        public void Deactivate()
        {
            foreach (var target in Targets)
            {
                target.SetActive(false);
            }
        }

        #endregion
    }
}
