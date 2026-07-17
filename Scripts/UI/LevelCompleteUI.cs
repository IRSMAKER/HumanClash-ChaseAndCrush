using System.Collections;
using TMPro;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class LevelCompleteUI : MonoBehaviour
    {
        #region VARIABLES

        [Header("REFERENCES")] 
        [SerializeField] private TextMeshProUGUI ScoreTextUI;

        #endregion

        #region INITIALIZATION

        private void OnEnable()
        {
            StartCoroutine(UpdateUI());
        }

        #endregion

        #region UPATE UI

        public IEnumerator UpdateUI()
        {
            yield return 0;

            if (LevelManager.Instance)
            {
                var kills = LevelManager.PlayerKills.ToString();
                var Hearts = LevelManager.CollectedFood.ToString();
                var Coins = LevelManager.CollectedCoins.ToString();
                var Score = LevelManager.EarnedScore.ToString();

                var FinalText = $"Kills: {kills}\nHearts: {Hearts}\nCoins: {Coins}\nScore: {Score}";

                if (ScoreTextUI)
                {
                    ScoreTextUI.text = FinalText;
                }

                // Update the player stats in PlayFab
                //if (PlayFabLogin.Instance)
                //{
                //    PlayFabLogin.Instance.AddPlayerCoins(LevelManager.CollectedCoins);
                    
                //    if (!Manager.PlayerRevived)
                //    {
                //        PlayFabLogin.Instance.AddPlayerScore(LevelManager.EarnedScore);
                //    }

                //    PlayFabLogin.Instance.SavePlayerData();
                //}
            }
        }

        #endregion
    }
}
