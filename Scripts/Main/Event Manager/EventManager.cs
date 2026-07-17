using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class EventManager : MonoBehaviour
    {
        #region VARIABLES

        public List<HumanClashEventClass> Events = new List<HumanClashEventClass>();

        private static EventManager instance;

        #endregion

        #region PROPERTIES

        public static EventManager Instance
        {
            get
            {
                if (!instance)
                {
                    instance = FindFirstObjectByType<EventManager>();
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

        public static void AddListener(string eventName, UnityAction listener)
        {
            if (Instance)
            {
                var existingItem = Instance.Events.Find(x => x.Name == eventName);
                if (existingItem != null)
                {
                    existingItem.Event.RemoveListener(listener);
                    existingItem.Event.AddListener(listener);
                }
                else
                {
                    var temp = new HumanClashEventClass { Name = eventName };
                    temp.Event.AddListener(listener);

                    Instance.Events.Add(temp);
                }
            }
        }

        public static bool RemoveListener(string eventName, UnityAction listener)
        {
            if (Instance)
            {
                var existingItem = Instance.Events.Find(x => x.Name == eventName);
                if (existingItem != null)
                {
                    existingItem.Event.RemoveListener(listener);

                    return true;
                }
            }

            return false;
        }

        public static bool TriggerEvent(string eventName)
        {
            if (Instance)
            {
                var existingItem = Instance.Events.Find(x => x.Name == eventName);
                if (existingItem != null)
                {
                    existingItem.Event.Invoke();

                    return true;
                }
            }

            return false;
        }


        public void InvokeEvent(string eventName)
        {
            var existingItem = Events.Find(x => x.Name == eventName);
            if (existingItem != null)
            {
                existingItem.Event.Invoke();
            }
        }

        #endregion
    }
}