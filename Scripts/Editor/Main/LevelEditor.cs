using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static PixelForgeStudiosSMCPVTLTDPK.UtilityManager;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class LevelEditor : EditorWindow
    {
        private string resourcesPath = "Assets/Human Clash - Chase And Run/Resources/LevelData";
        private GameplaySettingsSO GameplaySettings = null;
        private List<LevelDataSO> levels = new List<LevelDataSO>();
        private int currentIndex = 0;

        [MenuItem("Human Clash/Level Editor")]
        public static void ShowWindow()
        {
            GetWindow<LevelEditor>("Level Editor");
        }

        private void OnEnable()
        {
            GameplaySettings = Resources.Load<GameplaySettingsSO>("Gameplay Settings");

            LoadAllLevels();
        }

        private void LoadAllLevels()
        {
            levels = new List<LevelDataSO>();
            LevelDataSO[] loaded = Resources.LoadAll<LevelDataSO>("LevelData");
            levels.AddRange(loaded);

            // Ensure consistent ordering by file path
            // Sort numerically by asset name
            levels.Sort((a, b) =>
            {
                int aIndex = ExtractIndexFromName(a.name);
                int bIndex = ExtractIndexFromName(b.name);
                return aIndex.CompareTo(bIndex);
            });

            if (currentIndex >= levels.Count) currentIndex = Mathf.Max(0, levels.Count - 1);
        }

        private int ExtractIndexFromName(string name)
        {
            int index;
            if (int.TryParse(name, out index))
                return index;
            return int.MaxValue; // Put non-numeric names at the end
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Level Editor", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (levels.Count == 0)
            {
                EditorGUILayout.HelpBox("No levels found in Resources/LevelData.\nClick 'Create New' to start.", MessageType.Info);
                if (GUILayout.Button("Create New"))
                {
                    CreateNewLevel();
                }
            }
            else
            {
                EditorGUILayout.LabelField($"Total Levels: {levels.Count}");

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Previous") && currentIndex > 0)
                    currentIndex--;
                if (GUILayout.Button("Next") && currentIndex < levels.Count - 1)
                    currentIndex++;
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space();

                if (currentIndex >= 0 && currentIndex < levels.Count)
                {
                    LevelDataSO currentLevel = levels[currentIndex];
                    EditorGUILayout.LabelField($"Editing Level: {currentLevel.name}", EditorStyles.boldLabel);

                    // Draw all fields of the scriptable object
                    SerializedObject serializedLevel = new SerializedObject(currentLevel);
                    SerializedProperty iterator = serializedLevel.GetIterator();
                    bool enterChildren = true;
                    while (iterator.NextVisible(enterChildren))
                    {
                        if (iterator.propertyPath == "m_Script") continue; // skip script reference
                        EditorGUILayout.PropertyField(iterator, true);
                        enterChildren = false;
                    }
                    serializedLevel.ApplyModifiedProperties();

                    EditorGUILayout.Space();
                    EditorGUILayout.BeginHorizontal();

                    if (GUILayout.Button("Save"))
                    {
                        SaveCurrentLevel(currentLevel);
                    }
                    if (GUILayout.Button("Delete"))
                    {
                        if (EditorUtility.DisplayDialog("Delete Level?",
                            $"Are you sure you want to delete {currentLevel.name}?",
                            "Yes", "No"))
                        {
                            DeleteCurrentLevel(currentLevel);
                        }
                    }
                    if (GUILayout.Button("Create New"))
                    {
                        CreateNewLevel();
                    }

                    EditorGUILayout.EndHorizontal();
                }
            }
        }

        private void SaveCurrentLevel(LevelDataSO level)
        {
            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Saved level: {level.name}");
        }

        private void DeleteCurrentLevel(LevelDataSO level)
        {
            string path = AssetDatabase.GetAssetPath(level);
            if (!string.IsNullOrEmpty(path))
            {
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                ReindexLevels();
            }
        }

        private void CreateNewLevel()
        {
            if (!Directory.Exists(resourcesPath))
                Directory.CreateDirectory(resourcesPath);

            int newIndex = levels.Count;
            string assetPath = $"{resourcesPath}/{newIndex}.asset";

            LevelDataSO newLevel = ScriptableObject.CreateInstance<LevelDataSO>();

            // --- SAVE ---
            AssetDatabase.CreateAsset(newLevel, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            LoadAllLevels();
            currentIndex = levels.Count - 1;

            // --- BASE VALUES ---
            newLevel.groundTexture = GetRandomGroundTexture();
            newLevel.BoundryScale = 10f + newIndex;
            float spawnRadiusOffset = 3f;

            // Alternate boundary shape
            newLevel.boundaryShape = (newIndex % 2 == 0) ? BoundaryShape.Circular : BoundaryShape.Square;

            // --- MAX VALUES ---
            int maxNPCs = 50;
            int maxCoins = 150;
            int maxHearts = 300;
            int maxSprinters = 35;
            int maxBikes = 25;

            if (GameplaySettings)
            {
                maxNPCs = GameplaySettings.maxNPCs;
                maxCoins = GameplaySettings.maxCoins;
                maxHearts = GameplaySettings.maxHearts;
                maxSprinters = GameplaySettings.maxSprinters;
                maxBikes = GameplaySettings.maxBikes;
            }

            // --- NPCs ---
            newLevel.NPCsSpawnerSettings.RepeatSpawnCount = Mathf.Min(3 + (int)(newIndex * 0.3f), maxNPCs);
            newLevel.NPCsSpawnerSettings.SpawnRadius = newLevel.BoundryScale - spawnRadiusOffset;
            newLevel.npcStartingLevel = Random.Range(1, newLevel.NPCsSpawnerSettings.RepeatSpawnCount - 2);

            // --- Coins ---
            newLevel.CoinsSpawnerSettings.RepeatSpawnCount = Mathf.Min(5 + (int)(newIndex * 0.8f), maxCoins);
            newLevel.CoinsSpawnerSettings.SpawnRadius = newLevel.BoundryScale - spawnRadiusOffset;

            // --- Hearts ---
            newLevel.HeartsSpawnerSettings.RepeatSpawnCount = Mathf.Min(10 + (int)(newIndex * 2.5f), maxHearts);
            newLevel.HeartsSpawnerSettings.SpawnRadius = newLevel.BoundryScale - spawnRadiusOffset;

            // --- Sprinters ---
            int sprintersCount = 0;
            if (newIndex > 4)
            {
                sprintersCount = Mathf.Abs(2 * (newIndex / 5));
            }
            newLevel.SprintersSpawnerSettings.RepeatSpawnCount = Mathf.Min(sprintersCount, maxSprinters);
            newLevel.SprintersSpawnerSettings.SpawnRadius = newLevel.BoundryScale - spawnRadiusOffset;

            // --- Bikes ---
            int bikesCount = 0;
            if (newIndex > 4)
            {
                bikesCount = Mathf.Abs(newIndex / 5);
            }
            newLevel.BikesSpawnerSettings.RepeatSpawnCount = Mathf.Min(bikesCount, maxBikes);
            newLevel.BikesSpawnerSettings.SpawnRadius = newLevel.BoundryScale - spawnRadiusOffset;
        }


        private void ReindexLevels()
        {
            LoadAllLevels();

            for (int i = 0; i < levels.Count; i++)
            {
                string oldPath = AssetDatabase.GetAssetPath(levels[i]);
                string newPath = $"{resourcesPath}/{i}.asset";

                if (oldPath != newPath)
                {
                    AssetDatabase.RenameAsset(oldPath, $"{i}");
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            LoadAllLevels();

            if (currentIndex >= levels.Count) currentIndex = Mathf.Max(0, levels.Count - 1);
        }

        private Texture2D GetRandomGroundTexture()
        {
            if (GameplaySettings)
            {
                return GameplaySettings.groundTextures[Random.Range(0, GameplaySettings.groundTextures.Length - 1)];
            }

            return null;
        }
    }
}
