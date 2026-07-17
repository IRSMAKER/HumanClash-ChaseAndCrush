using System.Collections;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;
using UnityEngine.Events;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class FrontierPlayerUMAInitializer : MonoBehaviour
    {
        #region VARIABLES

        [SerializeField] private UMA.CharacterSystem.DynamicCharacterAvatar UMAController;
        [SerializeField] private FrontierUMAUIManager uMAUIManager;
        [SerializeField] private bool InitializeOnStart = true;
        [SerializeField] private float InitialGroundOffset = 1.5f;
        [SerializeField] private UnityEvent OnInitialized;

        #endregion

        #region PROPERTIES

        public FrontierUMAUIManager UMAUIManager
        {
            get
            {
                if (!uMAUIManager)
                {
                    return FrontierUMAUIManager.Instance;
                }

                return uMAUIManager;
            }
        }


        public UMA.CharacterSystem.DynamicCharacterAvatar Avatar
        {
            get
            {
                return UMAController;
            }
        }

        #endregion

        #region INITIALIZATION

        private void Start()
        {
            if (InitializeOnStart)
            {
                LoadUMAData();
            }
        }

        private void OnEnable()
        {
            EventManager.AddListener(Manager.OnPlayerDataLoadedEvent, LoadUMAData);
            EventManager.AddListener(Manager.OnLevelGeneratedEvent, Initialize);

            if (DatabaseManager.Instance)
            {
                DatabaseManager.Instance.OnPlayerDataLoadedSuccess.AddListener(LoadUMAData);
            }
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(Manager.OnPlayerDataLoadedEvent, LoadUMAData);
            EventManager.RemoveListener(Manager.OnLevelGeneratedEvent, Initialize);

            if (DatabaseManager.Instance)
            {
                DatabaseManager.Instance.OnPlayerDataLoadedSuccess.RemoveListener(LoadUMAData);
            }
        }

        private void Initialize()
        {
            SetPosition();
        }

        private void SetPosition()
        {
            if (LevelManager.Instance)
            {
                if (LevelManager.Instance.ActiveTerrain)
                {
                    var terrain = LevelManager.Instance.ActiveTerrain;
                    if (terrain)
                    {
                        transform.SetParent(terrain.transform);

                        transform.localPosition = new Vector3(terrain.terrainData.size.x / 2, InitialGroundOffset, terrain.terrainData.size.z / 2);

                        OnInitialized.Invoke();
                    }
                }
            }
        }

        #endregion

        #region RIGIDBODY AND COLLIDER

        public void BuildCharacter(bool build)
        {
            Avatar.BuildCharacter(build);
        }

        #endregion

        #region UMA DATA LOADING

        [ContextMenu("LOAD PLAYER UMA DATA")]
        public void LoadUMAData()
        {
            // LOAD DATA
            var data = PlayerPrefs.GetString("PlayerUMAData", "");

            // Check data from the server
            if (PlayFabLogin.Instance)
            {
                data = PlayFabLogin.Instance.PlayerAvatarUrl;
            }

            if (string.IsNullOrEmpty(data))
            {
                Avatar.LoadDefaultWardrobe();
                SaveAvatarData();
            }
            else
            {
                try
                {
                    AvatarDefinition adf = AvatarDefinition.FromCompressedString(data, '|');

                    LoadAvatarDefinition(Avatar, adf);

                    BuildCharacter(true);
                }
                catch (System.Exception)
                {
                    throw;
                }
            }
        }

        public void LoadAvatarDefinition(DynamicCharacterAvatar avatar, AvatarDefinition definition)
        {
            // Save the current race
            string originalRace = definition.RaceName; // avatar.activeRace.name;

            // Determine the corresponding "adult" race
            string adultRace = originalRace == "HumanBoy" ? "HumanMale" : originalRace == "HumanGirl" ? "HumanFemale" : originalRace;

            // Update the definition
            definition.RaceName = adultRace;

            // Load the modified AvatarDefinition
            avatar.LoadAvatarDefinition(definition);

            // Rebuild the character
            avatar.BuildCharacter(true);

            // Save the current wardrobe slots
            var currentRecipe = avatar.GetCurrentRecipe();

            // Change the race back to originalRace
            avatar.ChangeRace(originalRace, true);

            avatar.LoadFromRecipeString(currentRecipe, DynamicCharacterAvatar.LoadOptions.loadWardrobe);
        }

        [ContextMenu("SAVE PLAYER UMA DATA")]
        public void SaveAvatarData(bool invokeSuccessEvent = true)
        {
            if (UMAUIManager)
            {
                var compressedString = Avatar.GetAvatarDefinition(true).ToCompressedString("|");

                UMAUIManager.UMAData = compressedString;

                // Check data from the server
                if (DatabaseManager.Instance)
                {
                    DatabaseManager.Instance.UpdatePlayerAvatarUrl(UMAUIManager.UMAData, invokeSuccessEvent);
                }
                else
                {
                    PlayerPrefs.SetString("PlayerUMAData", UMAUIManager.UMAData);
                }
            }
        }

        #endregion

        #region GENDER SETUP

        public void SetMaleGender(bool isMale)
        {
            if (UMAController)
            {
                // Define the race to be used based on the gender
                string raceName = isMale ? "HumanBoy" : "HumanGirl";

                // Get the UMARaceData for the specified race
                UMAController.activeRace.SetRaceData();

                // Change the race of the UMA avatar
                UMAController.ChangeRace(raceName);
                UMAController.LoadDefaultWardrobe();
                UMAController.BuildCharacter(true);
            }
        }

        #endregion
    } 
}
