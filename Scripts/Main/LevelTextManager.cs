using PixelForgeStudiosSMCPVTLTDPK;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static System.Net.Mime.MediaTypeNames;
using Image = UnityEngine.UI.Image;

public class LevelTextManager : MonoBehaviour
{
    #region VARIABLES

    [Header("TOP PLAYERS UI SETTINGS")]
    public int maxTopPlayersToShow = 3;
    public RectTransform topPlayersUIContent;
    public TextMeshProUGUI topPlayerTextPrefab;
    private Dictionary<LevelControllerModule, TextMeshProUGUI> topPlayersTexts = new();

    [Header("PLAYER LEVEL SETTINGS")]
    public Camera UICamera;
    public RectTransform LevelUIContent;
    public TMP_FontAsset fontAsset;
    public TextAlignmentOptions textAlignment = TextAlignmentOptions.Center;
    public TextWrappingModes textWrappingMode = TextWrappingModes.NoWrap;
    public TextOverflowModes overflow = TextOverflowModes.Overflow;
    public float fontSize = 24f;
    public float textOffsetY = 1f;

    private Dictionary<LevelControllerModule, TextMeshProUGUI> levelTexts = new();

    [Header("ENEMY INDICATOR SETTINGS")]
    public RectTransform indicatorUIParent;
    public Image indicatorPrefab; // Assign a simple arrow/sprite in Inspector
    public float screenEdgeBuffer = 50f; // distance from edge of screen
    [SerializeField] private Sprite arrowSprite;
    [SerializeField] private Sprite crownSprite;

    [Header("ENEMY COUNTER UI")]
    public TextMeshProUGUI enemyCountText;
    public Slider enemyCountSlider;

    private int enemyCount = 0;

    private Dictionary<LevelControllerModule, Image> enemyIndicators = new();

    private LevelControllerModule playerController;

    #endregion

    #region PROPERTIES

    public static LevelTextManager Instance { get; private set; }

    #endregion

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    private void OnEnable()
    {
        EventManager.AddListener(Manager.OnAnyPlayerLevelChangedEvent, RefreshTopPlayersList);
    }

    private void OnDisable()
    {
        EventManager.RemoveListener(Manager.OnAnyPlayerLevelChangedEvent, RefreshTopPlayersList);
    }

    private void Start()
    {
        // Find player controller (assumes tag "Player")
        if (Manager.Instance && Manager.Instance.MainPlayer)
        {
            playerController = Manager.Instance.MainPlayer.GetComponent<LevelControllerModule>();
        }
        else
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj) playerController = playerObj.GetComponent<LevelControllerModule>();
        }

        if (enemyCountSlider != null)
        {
            enemyCountSlider.minValue = 0;
            enemyCountSlider.value = 0;
            enemyCountSlider.maxValue = 0;
        }

        StartCoroutine(UpdateLevelUI());
    }

    public void CreateLevelText(LevelControllerModule levelcontroller)
    {
        // --- Create Level Text ---
        if (!levelTexts.ContainsKey(levelcontroller))
        {
            GameObject textObject = new GameObject(levelcontroller.gameObject.name + "_LevelText");
            textObject.transform.SetParent(LevelUIContent);
            TextMeshProUGUI textComponent = textObject.AddComponent<TextMeshProUGUI>();
            textComponent.font = fontAsset;
            textComponent.textWrappingMode = textWrappingMode;
            textComponent.overflowMode = overflow;
            textComponent.text = $"Lv{levelcontroller.CurrentLevel}";
            textComponent.alignment = textAlignment;
            textComponent.fontSize = fontSize;

            levelTexts[levelcontroller] = textComponent;

            // === Update Enemy Counter ===
            if (enemyCountSlider != null)
            {
                enemyCountSlider.maxValue += 1; // increase capacity
            }

            // refresh text position
            UpdateLevelTextPosition(levelcontroller);

            // Update enemy UI right away
            UpdateEnemyCounterUI();
        }

        // --- Top Players List ---
        if (!topPlayersTexts.ContainsKey(levelcontroller) && topPlayersUIContent && topPlayerTextPrefab)
        {
            TextMeshProUGUI topTextComponent = Instantiate(topPlayerTextPrefab, topPlayersUIContent);
            topPlayersTexts[levelcontroller] = topTextComponent;
        }

        // --- Enemy Indicator (skip player) ---
        if (levelcontroller != playerController && !enemyIndicators.ContainsKey(levelcontroller) && indicatorPrefab && indicatorUIParent)
        {
            Image indicator = Instantiate(indicatorPrefab, indicatorUIParent);
            enemyIndicators[levelcontroller] = indicator;
        }

        UpdateLevelTextPosition(levelcontroller);
    }

    public void UpdateLevelText(LevelControllerModule levelController)
    {
        if (topPlayersTexts.TryGetValue(levelController, out TextMeshProUGUI topTextComponent))
        {
            if (levelController == playerController)
            {
                topTextComponent.text = PlayFabLogin.Instance.PlayerName;
            }
            else
            {
                topTextComponent.text = levelController.gameObject.name;
            }
        }
    }

    public void RefreshList()
    {
        // Cleanup null level texts
        var keysToRemove = levelTexts.Where(x => x.Key == null).Select(x => x.Key).ToList();
        foreach (var key in keysToRemove)
        {
            if (levelTexts.TryGetValue(key, out var txt)) Destroy(txt.gameObject);
            levelTexts.Remove(key);
        }

        // Cleanup null top texts
        var topKeysToRemove = topPlayersTexts.Where(x => x.Key == null).Select(x => x.Key).ToList();
        foreach (var key in topKeysToRemove)
        {
            if (topPlayersTexts.TryGetValue(key, out var txt)) Destroy(txt.gameObject);
            topPlayersTexts.Remove(key);
        }

        // Cleanup null indicators
        var indicatorKeysToRemove = enemyIndicators.Where(x => x.Key == null).Select(x => x.Key).ToList();
        foreach (var key in indicatorKeysToRemove)
        {
            if (enemyIndicators.TryGetValue(key, out var ind)) Destroy(ind.gameObject);
            enemyIndicators.Remove(key);
        }
    }

    public void RemoveLevelText(LevelControllerModule levelController)
    {
        RefreshList();

        if (levelTexts.TryGetValue(levelController, out var txt))
        {
            Destroy(txt.gameObject);
            levelTexts.Remove(levelController);
        }

        if (topPlayersTexts.TryGetValue(levelController, out var topTxt))
        {
            Destroy(topTxt.gameObject);
            topPlayersTexts.Remove(levelController);
        }

        if (enemyIndicators.TryGetValue(levelController, out var ind))
        {
            Destroy(ind.gameObject);
            enemyIndicators.Remove(levelController);
        }

        if (enemyCountSlider != null && enemyCountSlider.value > 0)
        {
            enemyCountSlider.value -= 1;
        }

        // Update enemy UI
        UpdateEnemyCounterUI();
    }

    private IEnumerator UpdateLevelUI()
    {
        while (true)
        {
            if (UICamera && UICamera.gameObject.activeSelf)
            {
                // Update Level Texts
                foreach (var pair in levelTexts)
                    UpdateLevelTextPosition(pair.Key);

                // Update Enemy Indicators
                foreach (var pair in enemyIndicators)
                    UpdateEnemyIndicator(pair.Key, pair.Value);

                // Update enemy counter every frame
                UpdateEnemyCounterUI();
            }

            yield return new WaitForEndOfFrame();
        }
    }

    private void UpdateLevelTextPosition(LevelControllerModule levelController)
    {
        if (!levelController) return;

        Vector3 worldPos = levelController.transform.position + new Vector3(0, textOffsetY, 0);
        Vector3 screenPos = UICamera.WorldToScreenPoint(worldPos);

        if (levelTexts.TryGetValue(levelController, out var txt))
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPos, null, out Vector2 localPoint);
            txt.rectTransform.localPosition = localPoint;
            txt.text = $"Lv{levelController.CurrentLevel}";
        }
    }

    private void UpdateEnemyIndicator(LevelControllerModule enemy, Image indicator)
    {
        if (!enemy || !playerController) return;

        // --- Find highest-level active enemy ---
        var activeTopPlayers = topPlayersTexts.Keys
            .Where(lc => lc != null && lc.gameObject.activeInHierarchy)
            .OrderByDescending(lc => lc.CurrentLevel)
            .ToList();

        LevelControllerModule highestEnemy = activeTopPlayers.FirstOrDefault();
        bool playerHasHighestLevel = playerController.CurrentLevel >= (highestEnemy?.CurrentLevel ?? 0);

        // --- Normal indicator logic ---
        Vector3 enemyWorldPos = enemy.transform.position;
        Vector3 screenPos = UICamera.WorldToScreenPoint(enemyWorldPos);

        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 dir = new Vector2(screenPos.x, screenPos.y) - screenCenter;

        if (screenPos.z < 0) dir = -dir;

        bool isOffScreen = screenPos.z < 0 ||
                           screenPos.x < 0 || screenPos.x > Screen.width ||
                           screenPos.y < 0 || screenPos.y > Screen.height;

        if (isOffScreen)
        {
            indicator.gameObject.SetActive(true);

            // Clamp arrow position to the screen edge
            float slope = dir.y / dir.x;
            Vector2 edgePos = screenCenter;

            if (Mathf.Abs(slope) < (Screen.height / (float)Screen.width))
            {
                edgePos.x = dir.x > 0 ? Screen.width - screenEdgeBuffer : screenEdgeBuffer;
                edgePos.y = screenCenter.y + slope * (edgePos.x - screenCenter.x);
            }
            else
            {
                edgePos.y = dir.y > 0 ? Screen.height - screenEdgeBuffer : screenEdgeBuffer;
                edgePos.x = screenCenter.x + (edgePos.y - screenCenter.y) / slope;
            }

            indicator.rectTransform.position = edgePos;

            // --- Pick sprite ---
            if (!playerHasHighestLevel && enemy == highestEnemy)
            {
                indicator.sprite = crownSprite;
                indicator.rectTransform.rotation = Quaternion.identity; // no rotation for crown
            }
            else
            {
                indicator.sprite = arrowSprite;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                indicator.rectTransform.rotation = Quaternion.Euler(0, 0, angle);
            }
        }
        else
        {
            indicator.gameObject.SetActive(false);
        }
    }

    private void UpdateEnemyCounterUI()
    {
        // Active enemies are all LevelControllerModules except the player
        int activeEnemies = levelTexts.Keys.Count(lc => lc != null && !lc.CompareTag("Player"));

        enemyCount = activeEnemies;

        if (enemyCountText != null)
        {
            enemyCountText.text = $"Enemies: {enemyCount}";
        }

        if (enemyCountSlider != null)
        {
            enemyCountSlider.value = enemyCount+1;
        }
    }

    private void RefreshTopPlayersList()
    {
        var sortedTopPlayers = topPlayersTexts.Keys.OrderByDescending(lc => lc.CurrentLevel).ToList();
        int index = 0;
        foreach (var lc in sortedTopPlayers)
        {
            if (topPlayersTexts.TryGetValue(lc, out var txt))
            {
                txt.transform.SetSiblingIndex(index);
                if (index < maxTopPlayersToShow)
                {
                    if (lc == playerController)
                    {
                        txt.text = $"{index + 1}. {PlayFabLogin.Instance.PlayerName} - {lc.CurrentLevel}";
                    }
                    else
                    {
                        txt.text = $"{index + 1}. {lc.gameObject.name} - {lc.CurrentLevel}";
                    }
                    txt.gameObject.SetActive(true);
                }
                else txt.gameObject.SetActive(false);
                index++;
            }
        }
    }

}
