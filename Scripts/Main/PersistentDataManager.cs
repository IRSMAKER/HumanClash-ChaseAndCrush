using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class PersistentDataManager : MonoBehaviour
    {
        #region VARIBALES
        
        private bool playerLogged = false; 

        #endregion

        #region PROPERTIES

        public bool PlayerLogged
        {
            get
            {
                return playerLogged;
            }
            set
            {
                playerLogged = value;
            }
        }

        // Static instance for Singleton
        public static PersistentDataManager Instance { get; private set; } 

        #endregion

        #region VARIABLES

        private void Awake()
        {
            // Ensure only one instance exists
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject); // Destroy duplicate
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject); // Persist between scenes
        } 

        #endregion
    } 
}
