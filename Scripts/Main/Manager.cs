using KikiNgao.SimpleBikeControl;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class Manager : MonoBehaviour
    {
        #region VARIABLES

        [Header("EVENTS")]
        [HumanClashEvent, SerializeField] private string OnPlayerLoginSuccess = "OnPlayerLoginSuccess";
        [HumanClashEvent, SerializeField] private string OnPlayerLoginFailed = "OnPlayerLoginFailed";
        [HumanClashEvent, SerializeField] private string OnPlayerLeaderboardUpdated = "OnPlayerLeaderboardUpdated";
        [HumanClashEvent, SerializeField] private string OnPlayerLeaderboardFailed = "OnPlayerLeaderboardFailed";
        [HumanClashEvent, SerializeField] private string OnLevelStarted = "OnLevelStarted";
        [HumanClashEvent, SerializeField] private string OnLevelCompleted = "OnLevelCompleted";
        [HumanClashEvent, SerializeField] private string OnGameWin = "OnGameWin";
        [HumanClashEvent, SerializeField] private string OnPlayerDeath = "OnPlayerDeath";
        [HumanClashEvent, SerializeField] private string OnPlayerDataLoaded = "OnPlayerDataLoaded";
        [HumanClashEvent, SerializeField] private string OnHeartCollected = "OnHeartCollected";
        [HumanClashEvent, SerializeField] private string OnCoinCollected = "OnCoinCollected";
        [HumanClashEvent, SerializeField] private string OnSprinterCollected = "OnSprinterCollected";
        [HumanClashEvent, SerializeField] private string OnEnemyDeath = "OnEnemyDeath";
        [HumanClashEvent, SerializeField] private string OnNewUser = "OnNewUser";
        [HumanClashEvent, SerializeField] private string OnRevivePlayerFailed = "OnRevivePlayerFailed";
        [HumanClashEvent, SerializeField] private string OnProfileNameChangeFailed = "OnProfileNameChangeFailed";
        [HumanClashEvent, SerializeField] private string OnProfileNameChangeSuccess = "OnProfileNameChangeSuccess";
        [HumanClashEvent, SerializeField] private string OnPlayerDataSavedSuccess = "OnPlayerDataSavedSuccess";
        [HumanClashEvent, SerializeField] private string OnPlayerDataSavedFailed = "OnPlayerDataSavedFailed";
        [HumanClashEvent, SerializeField] private string OnAnyPlayerLevelChanged = "OnAnyPlayerLevelChanged";
        [HumanClashEvent, SerializeField] private string OnConnectionBack = "OnConnectionBack";
        [HumanClashEvent, SerializeField] private string OnConnectionLost = "OnConnectionLost";
        [HumanClashEvent, SerializeField] private string OnLevelGenerated = "OnLevelGenerated";
        [HumanClashEvent, SerializeField] private string OnPlayerAvatarUpdated = "OnPlayerAvatarUpdated";

        [Header("REFERENCES")]
        [SerializeField] private GameObject Player;
        [SerializeField] private RandomUMASpawnerModule spawnerModule;
        [SerializeField] private GameplaySettingsSO GameplaySettings;
        [SerializeField] private CollectablesSettingsSO CollectableSettings;
        [SerializeField] private PlayerDefaultData playerDefaultData;

        private bool LevelStarted;
        private int CollectedCoinsCount;
        private bool playerRevived;

        #endregion

        #region PROPERTIES

        #region MAIN

        private static Manager _instance;

        public static Manager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<Manager>();
                }

                return _instance;
            }
        }

        public PlayerDefaultData PlayerDefaultData
        {
            get
            {
                playerDefaultData = playerDefaultData ? playerDefaultData : Resources.Load<PlayerDefaultData>("Player Database");

                return playerDefaultData;
            }
        }


        #endregion

        #region PLAYER

        public Sprite PlayerProfileIcon
        {
            get
            {
                if (PlayFabLogin.Instance)
                {
                    if (!string.IsNullOrEmpty(PlayFabLogin.Instance.PlayerProfileIconID))
                    {
                        var index = int.Parse(PlayFabLogin.Instance.PlayerProfileIconID);

                        if (index != -1 && index < PlayerDefaultData.ProfileIcons.Length)
                        {
                            return PlayerDefaultData.ProfileIcons[index];
                        } 
                    }
                }

                return null;
            }
        }

        public GameObject MainPlayer
        {
            get
            {
                return Player;
            }
        }

        public static bool PlayerRevived
        {
            get { return Instance.playerRevived; }
        }

        #endregion

        #region SPAWNERS

        public RandomUMASpawnerModule SpawnerModule
        {
            get
            {
                if (spawnerModule == null)
                {
                    spawnerModule = FindFirstObjectByType<RandomUMASpawnerModule>();
                }

                return spawnerModule;
            }
        }

        #endregion

        #region EVENTS

        #region CONNECTION EVENTS

        public static string OnLevelGeneratedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnLevelGenerated;
                }
                return "";
            }
        }

        public static string OnConnectionLostEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnConnectionLost;
                }
                return "";
            }
        }

        public static string OnConnectionBackEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnConnectionBack;
                }
                return "";
            }
        }

        public static string OnNewUserEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnNewUser;
                }

                return "";
            }
        }

        public static string OnPlayerLoginSuccessEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnPlayerLoginSuccess;
                }

                return "";
            }
        }

        public static string OnPlayerLoginFailedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnPlayerLoginFailed;
                }

                return "";
            }
        }

        public static string OnPlayerDataLoadedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnPlayerDataLoaded;
                }

                return "";
            }
        }

        public static string OnPlayerLeaderboardUpdatedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnPlayerLeaderboardUpdated;
                }

                return "";
            }
        }

        public static string OnPlayerLeaderboardFailedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnPlayerLeaderboardFailed;
                }

                return "";
            }
        }

        #endregion

        #region GAME PLAY

        public static string OnLevelStartedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnLevelStarted;
                }

                return "";
            }
        }

        public static string OnLevelCompletedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnLevelCompleted;
                }

                return "";
            }
        }

        public static string OnGameWinEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnGameWin;
                }

                return "";
            }
        }

        #endregion

        #region PLAYER

        public static string OnPlayerAvatarUpdatedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnPlayerAvatarUpdated;
                }
                return "";
            }
        }

        public static string OnAnyPlayerLevelChangedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnAnyPlayerLevelChanged;
                }
                return "";
            }
        }

        public static string OnPlayerDataSavedFailedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnPlayerDataSavedFailed;
                }
                return "";
            }
        }

        public static string OnPlayerDataSavedSuccessEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnPlayerDataSavedSuccess;
                }
                return "";
            }
        }

        public static string OnProfileChangeSuccessEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnProfileNameChangeSuccess;
                }
                return "";
            }
        }

        public static string OnProfileChangeFailedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnProfileNameChangeFailed;
                }
                return "";
            }
        }

        public static string OnPlayerDeathEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnPlayerDeath;
                }
                return "";
            }
        }

        public static string OnHeartCollectedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnHeartCollected;
                }
                return "";
            }
        }

        public static string OnCoinCollectedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnCoinCollected;
                }
                return "";
            }
        }

        public static string OnSprinterCollectedEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnSprinterCollected;
                }
                return "";
            }
        }

        #endregion

        #region ENEMY

        public static string OnEnemyDeathEvent
        {
            get
            {
                if (Instance)
                {
                    return Instance.OnEnemyDeath;
                }
                return "";
            }
        }

        #endregion

        #endregion

        #endregion

        #region INITIALIZATION

        private void Awake()
        {
            LevelStarted = false;
            GameplaySettings = GameplaySettings ? GameplaySettings : Resources.Load<GameplaySettingsSO>("Gameplay Settings");
            CollectableSettings = CollectableSettings ? CollectableSettings : Resources.Load<CollectablesSettingsSO>("Collectable Settings");
            playerDefaultData = playerDefaultData ? playerDefaultData : Resources.Load<PlayerDefaultData>("Player Database");

            Player = Player ? Player : GameObject.FindGameObjectWithTag("Player");
            spawnerModule = spawnerModule ? spawnerModule : LevelManager.Instance ? LevelManager.Instance.NPCSpawnerModule : null;
        }

        private void Start()
        {
            // Resume the game on start
            Time.timeScale = 1;

            // Recall the Internet check
            if (PlayFabLogin.Instance)
            {
                if (SceneManager.GetActiveScene().buildIndex != 0)
                {
                    PlayFabLogin.Instance.CheckInternet(); 
                }
            }
        }

        private void OnEnable()
        {
            EventManager.AddListener(OnLevelStarted, InitializePlayerData);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(OnLevelStarted, InitializePlayerData);
        }

        #endregion

        #region GAME PLAY SETTINGS

        private void InitializePlayerData()
        {
            CollectedCoinsCount = 0;
            LevelStarted = true;
        }

        public float? GetPlayerScaleUpFactor()
        {
            if (GameplaySettings)
            {
                return GameplaySettings.ScaleUpFactor;
            }

            return null;
        }

        public float? GetPlayerSpeedUpFactor()
        {
            if (GameplaySettings)
            {
                return GameplaySettings.SpeedUpFactor;
            }

            return null;
        }

        public AnimationCurve GetPlayerScaleUpAnimationCurve()
        {
            if (GameplaySettings)
            {
                return GameplaySettings.ScaleUpAnimationCurve;
            }

            return null;
        }

        #endregion

        #region PLAYER FIGHT SETUP

        public void CheckPlayerDuelFight(GameObject player1, GameObject player2)
        {
            var RB1 = player1.GetRigidbodyControllerModule();
            var RB2 = player2.GetRigidbodyControllerModule();

            var P1 = player1.GetLevelControllerModule();
            var P2 = player2.GetLevelControllerModule();

            // Check if players are on bike
            var Player1OnBike = OnBike(player1);
            var Player2OnBike = OnBike(player2);

            // Check if both players are on bike then bounce them back
            if (Player1OnBike && Player2OnBike)
            {
                ExitBike(player1);
                ExitBike(player2);

                if (RB1) RB1.BounceBack();
                if (RB2) RB2.BounceBack();
            }
            else
            // If both players are not on bike then check their levels and destroy the player with lower level
            if (!Player1OnBike && !Player2OnBike)
            {
                // Check both player's current level and player with higher level will win
                if (P1 && P2)
                {
                    if (P1.CurrentLevel > P2.CurrentLevel)
                    {
                        P1.LevelUp(P1.CurrentLevel + P2.CurrentLevel);
                        DestroyPlayer(player2);
                    }
                    else
                    {
                        P2.LevelUp(P2.CurrentLevel + P1.CurrentLevel);
                        DestroyPlayer(player1);
                    }
                }
            }
            else
            // If one player is on bike and the other is not then check their levels
            if (Player1OnBike || Player2OnBike)
            {
                ExitBike(player1);
                ExitBike(player2);

                if (RB1) RB1.BounceBack();
                if (RB2) RB2.BounceBack();

                //if (P1 && P2)
                //{
                //    // If player 1 level is higher than player 2 then destroy player 2
                //    if (P1.CurrentLevel > P2.CurrentLevel)
                //    {
                //        DestroyPlayer(player2);

                //        ExitBike(player1);

                //        if (RB1) RB1.BounceBack();
                //    }
                //    else
                //    if (P1.CurrentLevel < P2.CurrentLevel)
                //    {

                //    }
                //    else
                //    // If player 2 level is higher than player 1 then bounce back both players
                //    {
                //        if (RB1) RB1.BounceBack();
                //        if (RB2) RB2.BounceBack();
                //    }
                //}
            }
            //else
            //// If player 2 is on bike and player 1 is not then check their levels
            //if (!Player1OnBike && Player2OnBike)
            //{
            //    if (P1 && P2)
            //    {
            //        // If player 2 level is higher than player 1 then destroy player 1
            //        if (P2.CurrentLevel > P1.CurrentLevel)
            //        {
            //            DestroyPlayer(player1);

            //            if (RB2) RB2.BounceBack();
            //        }
            //        else
            //        // If player 1 level is higher than player 2 then bounce back both players
            //        {
            //            if (RB1) RB1.BounceBack();
            //            if (RB2) RB2.BounceBack();
            //        }
            //    }
            //}
        }

        private bool OnBike(GameObject player)
        {
            var biker = player.GetComponent<Biker>();
            var Bike = player.GetComponentInParent<SimpleBike>();
            if (biker && Bike)
            {
                return true;
            }
            return false;
        }

        private bool ExitBike(GameObject player)
        {
            var biker = player.GetComponent<Biker>();
            var Bike = player.GetComponentInParent<SimpleBike>();

            if (biker && Bike)
            {
                biker.ExitBike();

                DestroyBike(Bike);

                return true;
            }

            return false;
        }

        public void DestroyPlayer(GameObject player)
        {
            if (player != null)
            {
                player.name.Show();

                // Call VFX manager to spawn VFX
                VFXManager.SpawnVFX(player);

                // Check if the real player has destroyed
                if (player == Player)
                {
                    EventManager.TriggerEvent(OnPlayerDeath);

                    player.SetActive(false);
                }
                else
                {
                    // Remove the player from spawner list
                    if (spawnerModule)
                    {
                        spawnerModule.RefreshEnemyList();
                        spawnerModule.RemoveObject(player);
                    }

                    Destroy(player);

                    // Refresh LevelTextManager List
                    if (LevelTextManager.Instance)
                    {
                        LevelTextManager.Instance.RefreshList();
                    }
                    
                    EventManager.TriggerEvent(OnEnemyDeathEvent);
                }
            }
        }

        public static void DestroyBike(SimpleBike bike)
        {
            Destroy(bike.gameObject);
        }

        public void ReviewPlayer()
        {
            if (Player)
            {
                if (DatabaseManager.Instance)
                {
                    if (DatabaseManager.Instance.PlayerGems >= CollectableSettings.GemsCountPerReview)
                    {
                        Player.SetActive(true);

                        var animator = Player.GetComponent<AnimationControllerModule>();
                        if (animator)
                        {
                            animator.SetWalkState();
                        }

                        DatabaseManager.Instance.SubtractPlayerGems(CollectableSettings.GemsCountPerReview);
                        DatabaseManager.Instance.SavePlayerData(false, false);

                        playerRevived = true;
                    }
                    else
                    {
                        EventManager.TriggerEvent(OnRevivePlayerFailed);
                    }
                }
            }
            else
            {
                "Player not found!".Show();
            }
        }

        #endregion

        #region COLLECTABLE SETTINGS

        public float GetSprintDuration()
        {
            if (CollectableSettings)
            {
                return CollectableSettings.SprintDuration;
            }

            return 3;
        }

        internal void CollectCoin(GameObject player)
        {
            if (player == Player)
            {
                CollectedCoinsCount += CollectableSettings.CoinsCountPerCollect;
            }
        }

        #endregion

        #region IN GAME CONNECTION CHECK

        public void ConnectionLost()
        {
            if (LevelStarted)
            {
                if(SceneManagement.Instance)
                {
                    SceneManagement.Instance.RestartCurrentScene();
                }
            }
            else
            {
                if (DatabaseManager.Instance)
                {
                    DatabaseManager.Instance.LoadPlayerDataOffline();
                }
            }
        }

        public void ConnectionBack()
        {
            if (LevelStarted)
            {
                if (SceneManagement.Instance)
                {
                    SceneManagement.Instance.RestartCurrentScene();
                }
            }
            else
            {
                if (DatabaseManager.Instance)
                {
                    DatabaseManager.Instance.LoadPlayerDataOffline();
                }
            }
        }

        #endregion

        #region PUASE OR UNPAUSE GAME

        public void CheckPauseGame()
        {
            if (LevelStarted)
            {
                Time.timeScale = 0; 
            }
        }

        public void CheckUnPauseGame()
        {
            if (LevelStarted)
            {
                Time.timeScale = 1; 
            }
        }

        #endregion

        #region HELPER METHODS

        public string GetRandomEnemyBoyName()
        {
            if (GameplaySettings)
            {
                if (GameplaySettings.EnemyBoyNames.Length > 0)
                {
                    var index = Random.Range(0, GameplaySettings.EnemyBoyNames.Length);
                    return GameplaySettings.EnemyBoyNames[index];
                }
            }

            return "Enemy";
        }

        public string GetRandomEnemyGirlName()
        {
            if (GameplaySettings)
            {
                if (GameplaySettings.EnemyGirlNames.Length > 0)
                {
                    var index = Random.Range(0, GameplaySettings.EnemyGirlNames.Length);
                    return GameplaySettings.EnemyGirlNames[index];
                }
            }

            return "Enemy";
        }

        public Sprite GetUserProfileIconByID(int id)
        {
            if (PlayerDefaultData)
            {
                if (id != -1 && id < PlayerDefaultData.ProfileIcons.Length)
                {
                    return PlayerDefaultData.ProfileIcons[id];
                }
            }
            return null;
        }

        public Sprite[] GetAllUserProfileIcons()
        {
            if (PlayerDefaultData)
            {
                return PlayerDefaultData.ProfileIcons;
            }
            return null;
        }

        public void RateUs()
        {
            OpenLink("https://play.google.com/store/apps/details?id=" + Application.identifier);
        }

        public void OpenLink(string url)
        {
            if (!string.IsNullOrEmpty(url))
            {
                Application.OpenURL(url);
            }
            else
            {
                "URL is empty!".Show();
            }
        }

        #endregion
    }
}
