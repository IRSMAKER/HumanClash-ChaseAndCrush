using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class TutorialSystemManager : MonoBehaviour
    {
        #region VARIABLES

        public List<HumanClashTutorialClass> Tutorials = new List<HumanClashTutorialClass>();

        private static TutorialSystemManager instance;

        private HumanClashTutorialClass currentTutorial;

        [Header("EVENTS")]
        public UnityEvent OnTutorialStarted;
        public UnityEvent OnTutorialEnded;
        public UnityEvent OnTutorialShown;
        public UnityEvent OnTutorialHidden;

        #endregion

        #region PROPERTIES

        public static TutorialSystemManager Instance
        {
            get
            {
                if (!instance)
                {
                    instance = FindFirstObjectByType<TutorialSystemManager>();
                }

                return instance;
            }
        }

        #endregion

        #region INITIALIZATION

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
        }

        #endregion

        #region MAIN METHODS

        public static void StartTutorial(string tutorialName)
        {
            if (Instance)
            {
                var existingItem = Instance.Tutorials.Find(x => x.Name == tutorialName);
                if (existingItem != null)
                {
                    if (existingItem.isActive)
                    {
                        Instance.currentTutorial = existingItem;
                        existingItem.tutorialObject.SetActive(true);

                        instance.OnTutorialStarted.Invoke();
                    }

                    ShowCurrentStep();
                }
                else
                {
                    // log warning
                    Debug.LogWarning($"Tutorial with name {tutorialName} not found.");
                }
            }
        }

        public static void ShowTutorial(string tutorialName)
        {
            if (Instance)
            {
                var existingItem = Instance.Tutorials.Find(x => x.Name == tutorialName);
                if (existingItem != null)
                {
                    if (existingItem.isActive)
                    {
                        existingItem.tutorialObject.SetActive(true);

                        instance.OnTutorialShown.Invoke();
                    }
                }
                else
                {
                    // log warning
                    Debug.LogWarning($"Tutorial with name {tutorialName} not found.");
                }
            }
        }

        public static void HideTutorial(string tutorialName)
        {
            if (Instance)
            {
                var existingItem = Instance.Tutorials.Find(x => x.Name == tutorialName);
                if (existingItem != null)
                {
                    if (existingItem.isActive)
                    {
                        existingItem.tutorialObject.SetActive(false);

                        instance.OnTutorialHidden.Invoke();
                    }
                }
                else
                {
                    // log warning
                    Debug.LogWarning($"Tutorial with name {tutorialName} not found.");
                }
            }
        }

        public static void EndTutorial()
        {
            if (Instance)
            {
                if (Instance.currentTutorial != null)
                {
                    if (Instance.currentTutorial.isActive)
                    {
                        Instance.currentTutorial.stepIndex = 0;
                        Instance.currentTutorial.isCompleted = false;

                        if (Instance.currentTutorial.tutorialObject)
                        {
                            Instance.currentTutorial.tutorialObject.SetActive(false);
                        }

                        HideAllSteps();

                        instance.OnTutorialEnded.Invoke();
                    }
                }
                else
                {
                    // log warning
                    Debug.LogWarning($"Tutorial not found.");
                }
            }
        }

        public static void ShowNextTutorialStep()
        {
            if (Instance)
            {
                if (Instance.currentTutorial != null)
                {
                    Instance.currentTutorial.stepIndex++;

                    ShowCurrentStep();
                }
                else
                {
                    // log warning
                    Debug.LogWarning($"Tutorial not found.");
                }
            }
        }

        public static void ShowPreviousTutorialStep()
        {
            if (Instance)
            {
                if (Instance.currentTutorial != null)
                {
                    Instance.currentTutorial.stepIndex--;

                    ShowCurrentStep();
                }
                else
                {
                    // log warning
                    Debug.LogWarning($"Tutorial not found.");
                }
            }
        }

        private static void ShowCurrentStep()
        {
            if (Instance.currentTutorial != null)
            {
                if (Instance.currentTutorial.stepIndex > -1 && Instance.currentTutorial.stepIndex < Instance.currentTutorial.Steps.Count)
                {
                    HideAllSteps();

                    if (Instance.currentTutorial.Steps[Instance.currentTutorial.stepIndex])
                    {
                        Instance.currentTutorial.Steps[Instance.currentTutorial.stepIndex].SetActive(true);
                    }
                }

                Instance.currentTutorial.stepIndex = Mathf.Clamp(Instance.currentTutorial.stepIndex, 0, Instance.currentTutorial.Steps.Count - 1); 
            }
        }

        private static void HideAllSteps()
        {
            if (Instance.currentTutorial != null)
            {
                foreach (var step in Instance.currentTutorial.Steps)
                {
                    if (step)
                    {
                        step.SetActive(false);
                    }
                } 
            }
        }

        #endregion
    }
}
