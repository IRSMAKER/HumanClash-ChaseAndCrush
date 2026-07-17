using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class HumanClashManagerEditor : EditorWindow
    {
        #region VARIABLES

        private Vector2 scrollPosition;
        private int selectedIndex = 0;
        private SerializedObject[] serializedObjects;
        private string[] mainMenuButtons = new string[] { "GamePlay", "Identities", "Events", "Collectables Settings", "Player Database", "Tutorials" };

        #endregion

        #region INITIALIZATION

        [MenuItem("Human Clash/Manager")]
        public static void ShowWindow()
        {
            HumanClashManagerEditor window = GetWindow<HumanClashManagerEditor>();
            window.minSize = new Vector2(800, 600);
            window.Show();
        }

        private void OnEnable()
        {
            var settings = new[]
            {
                new { name = "Gameplay Settings", type = typeof(GameplaySettingsSO) },
                new { name = "Identity List", type = typeof(IdentityListSO) },
                new { name = "Events List", type = typeof(EventManagerSO) },
                new { name = "Collectable Settings", type = typeof(CollectablesSettingsSO) },
                new { name = "Player Database", type = typeof(PlayerDefaultData) },
                new { name = "Tutorials List", type = typeof(TutorialsDatabaseSO) },
            };

            serializedObjects = settings.Select(s => new SerializedObject(Resources.Load(s.name, s.type))).ToArray();
        }

        #endregion

        #region MAIN GUI

        private void OnGUI()
        {
            foreach (var obj in serializedObjects)
            {
                obj.Update();
            }

            EditorGUILayout.BeginHorizontal();

            // Left side menu
            EditorGUILayout.BeginVertical(GUILayout.Width(200));
            Rect rect = EditorGUILayout.BeginVertical();
            EditorGUI.DrawRect(new Rect(rect.xMax - 1, rect.yMin, 1, rect.height), new Color(0.5f, 0.5f, 0.5f, 0.5f));

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            GUIStyle selectedButtonStyle = new GUIStyle(GUI.skin.button);
            selectedButtonStyle.normal.background = MakeTex(2, 2, new Color(0f, 0f, 0f)); // Black background

            GUIStyle unselectedButtonStyle = new GUIStyle(GUI.skin.button);

            for (int i = 0; i < mainMenuButtons.Length; i++)
            {
                GUIStyle style = (i == selectedIndex) ? selectedButtonStyle : unselectedButtonStyle;
                if (GUILayout.Button(mainMenuButtons[i], style))
                {
                    selectedIndex = i;
                }
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndVertical();

            // Right side settings
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            ShowSettings(selectedIndex);
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();

            foreach (var obj in serializedObjects)
            {
                obj.ApplyModifiedProperties();
            }

            if (GUI.changed)
            {
                foreach (var obj in serializedObjects)
                {
                    EditorUtility.SetDirty(obj.targetObject);
                }
            }
        }

        private void ShowSettings(int index)
        {
            if (index < 0 || index >= serializedObjects.Length)
                return;

            var obj = serializedObjects[index];
            if (obj == null || obj.targetObject == null)
            {
                EditorGUILayout.HelpBox("Missing reference in Resources.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField(mainMenuButtons[index], EditorStyles.boldLabel);
            EditorGUILayout.Space();

            SerializedProperty property = obj.GetIterator();
            bool enterChildren = true;

            while (property.NextVisible(enterChildren))
            {
                // Skip "m_Script" so we don't render the script reference
                if (property.name == "m_Script")
                    continue;

                EditorGUILayout.PropertyField(property, true);
                enterChildren = false;
            }
        }

        //private void ShowSettings(int index)
        //{
        //    switch (index)
        //    {
        //        case 0:
        //            ShowGameplaySettings();
        //            break;
        //        case 1:
        //            ShowIdentitiesSettings();
        //            break;
        //        case 2:
        //            ShowEventsSettings();
        //            break;
        //        case 3:
        //            ShowCollectableSettings();
        //            break;
        //        case 4:
        //            ShowPlayerDatabaseSettings();
        //            break;
        //        case 5:
        //            ShowTutorialsDatabase();
        //            break;
        //    }
        //}

        #endregion

        #region MANUAL SETTINGS MENUS

        //private void ShowGameplaySettings()
        //{
        //    var gameplaySettings = serializedObjects[0];
        //    ShowSection("Level Settings", gameplaySettings, new[]
        //    {
        //        new PropertyInfo("maxNPCs", "The maximum number of NPCs to spawn in a level"),
        //        new PropertyInfo("maxCoins", "The maximum number of coins to spawn in a level"),
        //        new PropertyInfo("maxHearts", "The maximum number of hearts to spawn in a level"),
        //        new PropertyInfo("maxSprinters", "The maximum number of sprinters to spawn in a level"),
        //        new PropertyInfo("maxBikes", "The maximum number of bikes to spawn in a level"),
        //    });

        //    GUILayout.Space(6);
        //    ShowSection("Player Level Up Settings", gameplaySettings, new[]
        //    {
        //        new PropertyInfo("ScaleUpFactor", "The rate at which the player will scale up"),
        //        new PropertyInfo("SpeedUpFactor", "The rate at which the player will increase its speed"),
        //        new PropertyInfo("ScaleUpAnimationCurve", "It is used to how the player will scale up"),
        //    });

        //    GUILayout.Space(6);
        //    ShowSection("Score Settings", gameplaySettings, new[]
        //    {
        //        new PropertyInfo("perHeartScore", "The score which the player gets per heart"),
        //        new PropertyInfo("perKillScore", "The score which the player gets per kill"),
        //    });
        //}

        //private void ShowIdentitiesSettings()
        //{
        //    var identityList = serializedObjects[1];
        //    var identitiesProperty = identityList.FindProperty("identities");
        //    EditorGUILayout.PropertyField(identitiesProperty, true);
        //}

        //private void ShowEventsSettings()
        //{
        //    var eventManager = serializedObjects[2];
        //    var namesProperty = eventManager.FindProperty("Names");
        //    EditorGUILayout.PropertyField(namesProperty, true);
        //}

        //private void ShowCollectableSettings()
        //{
        //    var collectableSettings = serializedObjects[3];
        //    ShowSection("Coins Settings", collectableSettings, new[]
        //    {
        //        new PropertyInfo("CoinsCountPerCollect", "The count of coins which will be added to player database when collected"),
        //    });

        //    GUILayout.Space(6);
        //    ShowSection("Sprint Settings", collectableSettings, new[]
        //    {
        //        new PropertyInfo("SprintDuration", "The duration for which the player will sprint"),
        //    });
        //}

        //private void ShowPlayerDatabaseSettings()
        //{
        //    var playerDatabase = serializedObjects[4];
        //    ShowSection("Player Database Settings", playerDatabase, new[]
        //    {
        //        new PropertyInfo("ProfileIcons", "List of Icons that will be used as the profile icon"),
        //        new PropertyInfo("InitialLevel", "The initial level the player starts the game with"),
        //        new PropertyInfo("InitialCoins", "The initial coins the player starts the game with"),
        //        new PropertyInfo("InitialGems", "The initial gems the player starts the game with"),
        //        new PropertyInfo("InitialScore", "The initial score the player starts the game with"),
        //    });
        //}

        //private void ShowTutorialsDatabase()
        //{
        //    var eventManager = serializedObjects[5];
        //    var namesProperty = eventManager.FindProperty("Names");
        //    EditorGUILayout.PropertyField(namesProperty, true);
        //}

        //private void ShowSection(string sectionName, SerializedObject serializedObject, PropertyInfo[] properties)
        //{
        //    GUILayout.Label(sectionName);
        //    GUILayout.Space(6);

        //    EditorGUILayout.BeginHorizontal();
        //    GUILayout.Space(32);
        //    EditorGUILayout.BeginVertical();

        //    foreach (var property in properties)
        //    {
        //        var prop = serializedObject.FindProperty(property.name);
        //        var labelContent = new GUIContent(prop.displayName, property.tooltip);
        //        EditorGUILayout.PropertyField(prop, labelContent, false);
        //    }

        //    EditorGUILayout.EndVertical();
        //    EditorGUILayout.EndHorizontal();
        //    GUILayout.Space(6);
        //}

        #endregion

        #region HELPING METHODS

        private Texture2D MakeTex(int width, int height, Color col)
        {
            Color[] pix = new Color[width * height];
            for (int i = 0; i < pix.Length; i++)
            {
                pix[i] = col;
            }
            Texture2D result = new Texture2D(width, height);
            result.SetPixels(pix);
            result.Apply();
            return result;
        }

        private struct PropertyInfo
        {
            public string name;
            public string tooltip;

            public PropertyInfo(string name, string tooltip)
            {
                this.name = name;
                this.tooltip = tooltip;
            }
        }

        #endregion
    }
}