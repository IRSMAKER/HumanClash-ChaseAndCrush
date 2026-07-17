using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public static class UtilityManager
    {
        #region VARIABLES



        #endregion

        #region RANDOMIZATION

        private static System.Random random = new System.Random();

        public static int RandomChoose(params int[] numbers)
        {
            if (numbers.Length < 2)
            {
                throw new ArgumentException("At least two numbers are required.");
            }

            return numbers[random.Next(0, numbers.Length)];
        }

        public static float RandomChoose(params float[] numbers)
        {
            if (numbers.Length < 2)
            {
                throw new ArgumentException("At least two numbers are required.");
            }

            return numbers[random.Next(0, numbers.Length)];
        }

        #endregion

        #region EXTENSIONS

        /// <summary>
        /// Gets the RigidbodyControllerModule from a gameobject.
        /// First it will try to find the component on the gameobject itself, then in the children, and finally in the parents.
        /// </summary>
        /// <param name="monoBehaviour"></param>
        /// <returns></returns>
        public static RigidbodyControllerModule GetRigidbodyControllerModule(this GameObject monoBehaviour, bool searchInChildren = true, bool searchInParents = true)
        {
            if (monoBehaviour == null)
            {
                return null;
            }

            RigidbodyControllerModule levelController = monoBehaviour.GetComponent<RigidbodyControllerModule>();

            if (levelController == null && searchInChildren)
            {
                levelController = monoBehaviour.GetComponentInChildren<RigidbodyControllerModule>();
            }

            if (levelController == null && searchInParents)
            {
                levelController = monoBehaviour.GetComponentInParent<RigidbodyControllerModule>();
            }

            return levelController;
        }

        /// <summary>
        /// Gets the LevelControllerModule from a gameobject.
        /// First it will try to find the component on the gameobject itself, then in the children, and finally in the parents.
        /// </summary>
        /// <param name="monoBehaviour"></param>
        /// <returns></returns>
        public static LevelControllerModule GetLevelControllerModule(this GameObject monoBehaviour, bool searchInChildren = true, bool searchInParents = true)
        {
            if (monoBehaviour == null)
            {
                return null;
            }

            LevelControllerModule levelController = monoBehaviour.GetComponent<LevelControllerModule>();

            if (levelController == null && searchInChildren)
            {
                levelController = monoBehaviour.GetComponentInChildren<LevelControllerModule>();
            }

            if (levelController == null && searchInParents)
            {
                levelController = monoBehaviour.GetComponentInParent<LevelControllerModule>();
            }

            return levelController;
        }

        /// <summary>
        /// Gets the IdentityBase component from a gameobject.
        /// First it will try to find the component on the gameobject itself, then in the children, and finally in the parents.
        /// </summary>
        /// <param name="monoBehaviour"></param>
        /// <returns></returns>
        public static IdentityBase GetIdentity(this GameObject monoBehaviour, bool searchInChildren = true, bool searchInParents = true)
        {
            if (monoBehaviour == null)
            {
                return null;
            }

            IdentityBase identity = monoBehaviour.GetComponent<IdentityBase>();

            if (identity == null && searchInChildren)
            {
                identity = monoBehaviour.GetComponentInChildren<IdentityBase>();
            }
            if (identity == null && searchInParents)
            {
                identity = monoBehaviour.GetComponentInParent<IdentityBase>();
            }

            return identity;
        }

        #endregion

        #region INTERFACES

        public interface ITriggerable
        {
            void Trigger();
        }

        #endregion

        #region ENUMS

        public enum BoundaryShape 
        { 
            Circular, 
            Square 
        }

        public enum ShapeEnum
        {
            Circle,
            Square,
            Sphere,
            Box
        }

        #endregion
    }

    #region OTHER CLASSES

    [System.Serializable]
    public class HumanClashEventClass
    {
        [HumanClashEvent] public string Name;
        public UnityEvent Event = new UnityEvent();
    }

    [System.Serializable]
    public class HumanClashTutorialClass
    {
        [HumanClashTutorial] public string Name;
        public GameObject tutorialObject;
        public List<GameObject> Steps = new List<GameObject>();
        public bool isCompleted;
        public bool isActive;
        public int stepIndex;
    }

    #endregion

#if UNITY_EDITOR

    #region PROPERTY DRAWERS

    #region BASE

    public abstract class BaseListDrawer<T> : PropertyDrawer where T : ScriptableObject
    {
        protected T list;

        protected abstract string ListName { get; }
        protected abstract string[] GetListNames(T list);

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (list == null)
            {
                list = Resources.Load<T>(ListName);
            }

            EditorGUI.BeginProperty(position, label, property);

            string[] names = GetListNames(list);
            int selectedIndex = Array.IndexOf(names, property.stringValue);

            if (selectedIndex <= -1)
            {
                selectedIndex = 0;
                property.stringValue = names.Length > 0 ? names[0] : "";
            }

            selectedIndex = EditorGUI.Popup(position, label.text, selectedIndex, names);

            if (selectedIndex >= 0 && selectedIndex < names.Length)
            {
                property.stringValue = names[selectedIndex];
            }

            EditorGUI.EndProperty();
        }
    }

    #endregion

    #region HUMAN CLASH IDENTITY LIST

    [CustomPropertyDrawer(typeof(HumanClashIdentityAttribute))]
    public class HumanClashIdentityDrawer : BaseListDrawer<IdentityListSO>
    {
        protected override string ListName => "Identity List";
        protected override string[] GetListNames(IdentityListSO list) => list.identities.ToArray();
    }

    //[CustomPropertyDrawer(typeof(HumanClashIdentityAttribute))]
    //public class HumanClashIdentityDrawer : PropertyDrawer
    //{
    //    private IdentityListSO identityList;

    //    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    //    {
    //        if (identityList == null)
    //        {
    //            identityList = Resources.Load<IdentityListSO>("Identity List");
    //        }

    //        EditorGUI.BeginProperty(position, label, property);

    //        string[] identities = identityList.identities.ToArray();
    //        int selectedIndex = Array.IndexOf(identities, property.stringValue);

    //        if (selectedIndex <= -1)
    //        {
    //            selectedIndex = 0;
    //            property.stringValue = identities.Length > 0 ? identities[0] : "";
    //        }

    //        selectedIndex = EditorGUI.Popup(position, label.text, selectedIndex, identities);

    //        if (selectedIndex >= 0 && selectedIndex < identities.Length)
    //        {
    //            property.stringValue = identities[selectedIndex];
    //        }

    //        EditorGUI.EndProperty();
    //    }
    //}

    #endregion

    #region HUMAN CLASH EVENT LIST

    [CustomPropertyDrawer(typeof(HumanClashEventAttribute))]
    public class HumanClashEventDrawer : BaseListDrawer<EventManagerSO>
    {
        protected override string ListName => "Events List";
        protected override string[] GetListNames(EventManagerSO list) => list.Names.ToArray();
    }

    //[CustomPropertyDrawer(typeof(HumanClashEventAttribute))]
    //public class HumanClashEventDrawer : PropertyDrawer
    //{
    //    private EventManagerSO eventList;

    //    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    //    {
    //        if (eventList == null)
    //        {
    //            eventList = Resources.Load<EventManagerSO>("Events List");
    //        }

    //        EditorGUI.BeginProperty(position, label, property);

    //        string[] identities = eventList.Names.ToArray();
    //        int selectedIndex = Array.IndexOf(identities, property.stringValue);

    //        if (selectedIndex <= -1)
    //        {
    //            selectedIndex = 0;
    //            property.stringValue = identities.Length > 0 ? identities[0] : "";
    //        }

    //        selectedIndex = EditorGUI.Popup(position, label.text, selectedIndex, identities);

    //        if (selectedIndex >= 0 && selectedIndex < identities.Length)
    //        {
    //            property.stringValue = identities[selectedIndex];
    //        }

    //        EditorGUI.EndProperty();
    //    }
    //}

    #endregion

    #region HUMAN CLASH TUTORIALS LIST

    [CustomPropertyDrawer(typeof(HumanClashTutorialAttribute))]
    public class HumanClashTutorialDrawer : BaseListDrawer<TutorialsDatabaseSO>
    {
        protected override string ListName => "Tutorials List";
        protected override string[] GetListNames(TutorialsDatabaseSO list) => list.Names.ToArray();
    }

    //[CustomPropertyDrawer(typeof(HumanClashTutorialAttribute))]
    //public class HumanClashTutorialDrawer : PropertyDrawer
    //{
    //    private TutorialsDatabaseSO tutorialsList;

    //    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    //    {
    //        if (tutorialsList == null)
    //        {
    //            tutorialsList = Resources.Load<TutorialsDatabaseSO>("Tutorials List");
    //        }

    //        EditorGUI.BeginProperty(position, label, property);

    //        string[] identities = tutorialsList.Names.ToArray();
    //        int selectedIndex = Array.IndexOf(identities, property.stringValue);

    //        if (selectedIndex <= -1)
    //        {
    //            selectedIndex = 0;
    //            property.stringValue = identities.Length > 0 ? identities[0] : "";
    //        }

    //        selectedIndex = EditorGUI.Popup(position, label.text, selectedIndex, identities);

    //        if (selectedIndex >= 0 && selectedIndex < identities.Length)
    //        {
    //            property.stringValue = identities[selectedIndex];
    //        }

    //        EditorGUI.EndProperty();
    //    }
    //}

    #endregion

    #endregion

    #region CUSTOM EDITORS

    #region HUMAN CLASH EVENT MANAGER

    [CustomEditor(typeof(EventManager))]
    public class EventManagerEditor : Editor
    {
        private EventManagerSO eventList;

        private void OnEnable()
        {
            eventList = Resources.Load<EventManagerSO>("Events List");
        }

        public override void OnInspectorGUI()
        {
            EventManager eventManager = (EventManager)target;

            SerializedProperty eventsProperty = serializedObject.FindProperty("Events");

            // Remove items that don't match with any of the eventList names
            for (int i = eventsProperty.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty eventItemProperty = eventsProperty.GetArrayElementAtIndex(i);
                SerializedProperty nameProperty = eventItemProperty.FindPropertyRelative("Name");
                if (!eventList.Names.Contains(nameProperty.stringValue))
                {
                    eventsProperty.DeleteArrayElementAtIndex(i);
                }
            }

            // Add or draw existing items
            foreach (string eventName in eventList.Names)
            {
                bool found = false;
                for (int i = 0; i < eventsProperty.arraySize; i++)
                {
                    SerializedProperty eventItemProperty = eventsProperty.GetArrayElementAtIndex(i);
                    SerializedProperty nameProperty = eventItemProperty.FindPropertyRelative("Name");
                    if (nameProperty.stringValue == eventName)
                    {
                        found = true;
                        EditorGUILayout.PropertyField(eventItemProperty);
                        break;
                    }
                }

                if (!found)
                {
                    eventsProperty.InsertArrayElementAtIndex(eventsProperty.arraySize);
                    SerializedProperty newEventItemProperty = eventsProperty.GetArrayElementAtIndex(eventsProperty.arraySize - 1);
                    SerializedProperty newNameProperty = newEventItemProperty.FindPropertyRelative("Name");
                    newNameProperty.stringValue = eventName;
                    EditorGUILayout.PropertyField(newEventItemProperty);
                }
            }

            serializedObject.ApplyModifiedProperties();
        }
    }

    #endregion

    #region HUMAN CLASH EVENT MANAGER

    [CustomEditor(typeof(TutorialSystemManager))]
    public class TutorialSystemManagerEditor : Editor
    {
        private TutorialsDatabaseSO tutorialsList;

        private void OnEnable()
        {
            tutorialsList = Resources.Load<TutorialsDatabaseSO>("Tutorials List");
        }

        public override void OnInspectorGUI()
        {
            TutorialSystemManager tutorialsManager = (TutorialSystemManager)target;

            SerializedProperty eventsProperty = serializedObject.FindProperty("Tutorials");
            SerializedProperty OnTutorialStarted = serializedObject.FindProperty("OnTutorialStarted");
            SerializedProperty OnTutorialEnded = serializedObject.FindProperty("OnTutorialEnded");
            SerializedProperty OnTutorialShown = serializedObject.FindProperty("OnTutorialShown");
            SerializedProperty OnTutorialHidden = serializedObject.FindProperty("OnTutorialHidden");

            // Remove items that don't match with any of the eventList names
            for (int i = eventsProperty.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty eventItemProperty = eventsProperty.GetArrayElementAtIndex(i);
                SerializedProperty nameProperty = eventItemProperty.FindPropertyRelative("Name");
                if (!tutorialsList.Names.Contains(nameProperty.stringValue))
                {
                    eventsProperty.DeleteArrayElementAtIndex(i);
                }
            }

            // Add or draw existing items
            foreach (string eventName in tutorialsList.Names)
            {
                bool found = false;
                for (int i = 0; i < eventsProperty.arraySize; i++)
                {
                    SerializedProperty eventItemProperty = eventsProperty.GetArrayElementAtIndex(i);
                    SerializedProperty nameProperty = eventItemProperty.FindPropertyRelative("Name");
                    if (nameProperty.stringValue == eventName)
                    {
                        found = true;
                        EditorGUILayout.PropertyField(eventItemProperty);
                        break;
                    }
                }

                if (!found)
                {
                    eventsProperty.InsertArrayElementAtIndex(eventsProperty.arraySize);
                    SerializedProperty newEventItemProperty = eventsProperty.GetArrayElementAtIndex(eventsProperty.arraySize - 1);
                    SerializedProperty newNameProperty = newEventItemProperty.FindPropertyRelative("Name");
                    newNameProperty.stringValue = eventName;
                    EditorGUILayout.PropertyField(newEventItemProperty);
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(OnTutorialStarted);
            EditorGUILayout.PropertyField(OnTutorialEnded);
            EditorGUILayout.PropertyField(OnTutorialShown);
            EditorGUILayout.PropertyField(OnTutorialHidden);


            serializedObject.ApplyModifiedProperties();
        }
    }

    #endregion

    #endregion

#endif

    #region PROPERTIES ATTRIBUTES

    public class HumanClashTutorialAttribute : PropertyAttribute
    {
    }

    public class HumanClashEventAttribute : PropertyAttribute
    {
    }

    public class HumanClashIdentityAttribute : PropertyAttribute
    {
    } 

    #endregion
}
