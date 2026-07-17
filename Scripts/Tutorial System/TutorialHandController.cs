using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.Animations;

#endif

namespace PixelForgeStudiosSMCPVTLTDPK
{
	public class TutorialHandController : MonoBehaviour
	{
		#region VARIABLES

		public string currentStateName;
		public Animator animator;

        #endregion

        #region INITIALIZATION

        private void Start()
        {
            animator = animator ? animator : GetComponent<Animator>();

            if (animator)
            {
                animator.Play(currentStateName);
            }
        }

        private void OnEnable()
        {
            if (animator)
            {
                animator.Play(currentStateName);
            }
        }

        #endregion
    }

    #region CUSTOM EDITOR

#if UNITY_EDITOR
    [CustomEditor(typeof(TutorialHandController))]
    public class TutorialHandControllerEditor : Editor
    {
        private TutorialHandController controller;
        private string[] stateNames;

        private void OnEnable()
        {
            controller = (TutorialHandController)target;
            Animator animator = controller.animator;
            if (!animator) animator = controller.GetComponent<Animator>();

            if (animator != null)
            {
                AnimatorController animatorController = animator.runtimeAnimatorController as AnimatorController;
                if (animatorController != null)
                {
                    stateNames = GetStateNames(animatorController);
                }
            }
        }

        private string[] GetStateNames(AnimatorController animatorController)
        {
            List<string> stateNames = new List<string>();
            foreach (AnimatorControllerLayer layer in animatorController.layers)
            {
                foreach (ChildAnimatorState state in layer.stateMachine.states)
                {
                    stateNames.Add(state.state.name);
                }
            }
            return stateNames.ToArray();
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            EditorGUILayout.Space();
            if (controller.animator)
            {
                if (stateNames != null && stateNames.Length > 0)
                {
                    int currentIndex = Array.IndexOf(stateNames, controller.currentStateName);
                    if (currentIndex == -1) currentIndex = 0;

                    int newIndex = EditorGUILayout.Popup("Initial Clip", currentIndex, stateNames);
                    if (newIndex != currentIndex)
                    {
                        Undo.RecordObject(controller, "Change Current Clip Name");
                        controller.currentStateName = stateNames[newIndex];
                    }
                }
                else
                {
                    EditorGUILayout.LabelField("No states found in AnimatorController");
                }
            }
        }
    } 
#endif

    #endregion
}
