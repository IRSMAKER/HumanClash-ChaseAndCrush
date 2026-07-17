using PixelForgeStudiosPK;
using Unity.VisualScripting;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class GameSettingsUI : MonoBehaviour
    {
        #region VARIABLES

        [SerializeField] private MenuToggle musicToggle;
        [SerializeField] private MenuToggle soundToggle;
        [SerializeField] private MenuToggle genderToggle;

        #endregion

        #region INITIALIZATION

        private void OnEnable()
        {
            EventManager.AddListener(Manager.OnPlayerDataLoadedEvent, UpdateUI);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(Manager.OnPlayerDataLoadedEvent, UpdateUI);
        }

        #endregion

        #region METHODS

        public void UpdateUI()
        {
            if (PlayerPrefs.HasKey("Music"))
            {
                var isOn = PlayerPrefs.GetInt("Music") > 0;

                if(musicToggle) musicToggle.Set(isOn, false);
            }

            if (PlayerPrefs.HasKey("Sound"))
            {
                var isOn = PlayerPrefs.GetInt("Sound") > 0;

                if(soundToggle) soundToggle.Set(isOn, false);
            }

            if (DatabaseManager.Instance)
            {
                if (DatabaseManager.Instance.IsGenderMale)
                {
                    if(genderToggle) genderToggle.Set(false, false);
                }
                else
                {
                    if (genderToggle) genderToggle.Set(true, false);
                }
            }
        }

        #endregion
    }
}
