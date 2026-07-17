using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class AudioManager : MonoBehaviour
    {
        #region VARIABLES

        // List of audio events
        public List<AudioEvent> audioEvents = new List<AudioEvent>();

        // Dictionary to store audio clips for each event
        private Dictionary<string, AudioClip> audioClips = new Dictionary<string, AudioClip>();

        [Header("REFERENCES"), Space(6)]
        // Audio source component
        [SerializeField] private AudioSource audioEventSource;
        [SerializeField] private AudioSource menuAudioSource;
        [SerializeField] private AudioClip buttonClickClip;

        private bool buttonTouchEnded = false;

        #endregion

        #region CONTEXT MENUS

#if UNITY_EDITOR

        [ContextMenu("Update Audio Events List")]
        private void CheckUpdateAudioEventsList()
        {
            var EventsSO = Resources.Load<EventManagerSO>("Events List");
            if (EventsSO)
            {
                foreach (var Event in EventsSO.Names)
                {
                    var found = audioEvents.Find(e => e.eventName == Event);
                    if (found == null)
                    {
                        var newAudioEvent = new AudioEvent { eventName = Event, audioClip = null };
                        audioEvents.Add(newAudioEvent);
                    }
                }
            }
        }
#endif

        #endregion

        #region INITIALIZATION

        private void Awake()
        {
            // Initialize audio source component
            audioEventSource = audioEventSource ? audioEventSource : GetComponent<AudioSource>() ? GetComponent<AudioSource>() : gameObject.AddComponent<AudioSource>();

            InitializeAudioEvents();
        }

        #endregion

        #region MAIN UPDATE

        private void Update()
        {
            CheckForButtonClick();
        }

        #endregion

        #region AUDIO EVENTS

        private void InitializeAudioEvents()
        {
            audioClips.Clear();

            // Populate dictionary with audio clips
            foreach (AudioEvent audioEvent in audioEvents)
            {
                audioClips[audioEvent.eventName] = audioEvent.audioClip;
            }

            // Add listeners for events
            foreach (AudioEvent audioEvent in audioEvents)
            {
                EventManager.AddListener(audioEvent.eventName, () => PlayAudioClip(audioEvent.eventName));
            }
        }

        #endregion

        #region MENU SOUNDS

        public void CheckForButtonClick()
        {
            // Check if there's a touch input
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.touches.Count > 0)
            {
                // Get the first touch
                TouchControl touch = touchscreen.touches[0];

                // Check if the touch is a tap (i.e., the finger is lifted)
                if (touch.phase.ReadValue() == TouchPhase.Began)
                {
                    buttonTouchEnded = false; // Reset the flag when a new touch begins
                }

                if (touch.press.ReadValue() == 0f && touch.phase.ReadValue() == TouchPhase.Ended && !buttonTouchEnded)
                {
                    buttonTouchEnded = true; // Set the flag

                    // Get the selected object from the EventSystem
                    PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
                    pointerEventData.position = touch.position.ReadValue();

                    List<RaycastResult> results = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(pointerEventData, results);

                    // Check if there's a result
                    if (results.Count > 0)
                    {
                        // Get the first result
                        GameObject selectedObject = results[0].gameObject;

                        // Check if the selected object has a Button component
                        Button button = selectedObject.GetComponent<Button>();

                        if (button == null)
                        {
                            button = selectedObject.GetComponentInChildren<Button>();
                        }

                        if (button == null)
                        {
                            button = selectedObject.GetComponentInParent<Button>();
                        }

                        if (button != null)
                        {
                            // The selected object is a Button
                            menuAudioSource.PlayOneShot(buttonClickClip);
                        }
                    }
                }
            }
            else
            {
                buttonTouchEnded = false; // Reset the flag when there's no touch
            }
        }

        #endregion

        #region HELPER METHODS

        // Method to play audio clip based on event
        private void PlayAudioClip(string eventName)
        {
            // Check if audio clip exists for the event
            if (audioClips.ContainsKey(eventName))
            {
                // Play the audio clip
                audioEventSource.clip = audioClips[eventName];
                audioEventSource.Play();
            }
        } 

        #endregion

        #region DESTROY

        private void OnDestroy()
        {
            // Remove listeners for events
            foreach (AudioEvent audioEvent in audioEvents)
            {
                EventManager.RemoveListener(audioEvent.eventName, () => PlayAudioClip(audioEvent.eventName));
            }
        } 

        #endregion

        #region SUB CLASSES

        [System.Serializable]
        public class AudioEvent
        {
            [HumanClashEvent] public string eventName;
            public AudioClip audioClip;
        } 

        #endregion
    } 
}