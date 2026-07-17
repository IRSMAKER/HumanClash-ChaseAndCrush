using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class PlayerLevelDisplayer : MonoBehaviour
    {
        #region VARIABLES

        [SerializeField] private LevelControllerModule levelControllerModule;
        [SerializeField] private bool initializeOnStart = true;
        private LevelTextManager levelTextManager
        {
            get
            {
                if (LevelTextManager.Instance)
                {
                    return LevelTextManager.Instance;
                }

                return null;
            }
        }

        #endregion

        #region INITIALIZATION

        private void Start()
        {
            if (initializeOnStart)
            {
                Initialize();
            }
        }

        private void OnEnable()
        {
            EventManager.AddListener(Manager.OnPlayerDataLoadedEvent, Initialize);
            levelControllerModule.OnLevelUp.AddListener(UpdateLevelUI);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(Manager.OnPlayerDataLoadedEvent, Initialize);
            levelControllerModule.OnLevelUp.RemoveListener(UpdateLevelUI);
        }

        private void Initialize()
        {
            // Create a new level text for this player
            if (levelTextManager && levelControllerModule)
            {
                levelTextManager.CreateLevelText(levelControllerModule); 
            }
        }

        #endregion

        #region UI METHODS

        public void UpdateLevelUI(int level)
        {
            if (levelTextManager && levelControllerModule)
            {
                levelTextManager.UpdateLevelText(levelControllerModule); 
            }
        }

        #endregion

        #region DESTROY

        private void OnDestroy()
        {
            // Remove the level text when the player is destroyed
            if (levelTextManager && levelControllerModule)
            {
                levelTextManager.RemoveLevelText(levelControllerModule); 
            }
        } 

        #endregion
    } 
}