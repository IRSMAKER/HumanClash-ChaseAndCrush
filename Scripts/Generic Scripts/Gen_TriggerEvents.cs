using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using static PixelForgeStudiosSMCPVTLTDPK.UtilityManager;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class Gen_TriggerEvents : MonoBehaviour
    {
        #region VARIABLES

        public bool IsActive = true;

        public List<TriggerObjectClass> ObjectsToDetect = new List<TriggerObjectClass>();

        #endregion

        #region TRIGGER SETUP

        private void OnTriggerEnter(Collider other)
        {
            if (IsActive)
            {
                var TriggerData = DetectObject(other.gameObject);

                if (TriggerData != null)
                {
                    Debug.Log(other.gameObject.name + " Entered the trigger");

                    // Check if the object is an ITriggerable
                    if (TriggerData.ObjectIsTriggerable)
                    {
                        if (other.gameObject.TryGetComponent(out ITriggerable triggerable))
                        {
                            triggerable.Trigger();
                        }
                    }

                    TriggerData.OnEnter.Invoke(other.gameObject);

                    AddTriggerObject(other.gameObject);
                }
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (IsActive)
            {
                var TriggerData = DetectObject(other.gameObject);

                if (TriggerData != null)
                {
                    Debug.Log(other.gameObject.name + " Stay in trigger");

                    TriggerData.OnStay.Invoke(other.gameObject);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsActive)
            {
                var TriggerData = DetectObject(other.gameObject);

                if (TriggerData != null)
                {
                    Debug.Log(other.gameObject.name + " Exit the trigger");

                    TriggerData.OnExit.Invoke(other.gameObject);

                    RemoveTriggerObject(other.gameObject);
                }
            }
        }

        #endregion

        #region OTHER METHODS

        public void SetIsActiveState(bool active)
        {
            IsActive = active;

            if (!IsActive)
            {
                foreach (var Object in ObjectsToDetect)
                {
                    Object.OnExit.Invoke(null);
                }
            }
        }

        public TriggerObjectClass DetectObject(GameObject Object)
        {
            foreach (var _Object in ObjectsToDetect)
            {
                var temp = _Object.DetectObject(Object);

                if (temp != null)
                {
                    return temp;
                }
            }

            return null;
        }

        public bool CanDetectObjectWithTag(GameObject Object)
        {
            foreach (var _Object in ObjectsToDetect)
            {
                if (_Object.CanDetectObject(Object))
                {
                    return true;
                }
            }

            return false;
        }

        public bool AddTriggerObject(GameObject TriggerObject)
        {
            foreach (var Data in ObjectsToDetect)
            {
                if (Data.AddTriggerObject(TriggerObject))
                {
                    return true;
                }
            }

            return false;
        }
        public bool RemoveTriggerObject(GameObject TriggerObject)
        {
            foreach (var Data in ObjectsToDetect)
            {
                if (Data.RemoveTriggerObject(TriggerObject))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region SUB CLASSES

        [System.Serializable]
        public class TriggerObjectClass
        {
            public string TagToDetect;
            public bool DetectByComponent;
            public bool LoopChildrens;
            public Component componentToDetect;
            [HumanClashIdentity] public string IdentityToDetect;
            [Tooltip("Checks if the triggered object is an ITriggerable")]
            public bool ObjectIsTriggerable;
            public List<GameObject> TriggeredObjects = new List<GameObject>();
            public EnvokeObjectEvent OnEnter;
            public EnvokeObjectEvent OnExit;
            public EnvokeObjectEvent OnStay;

            public TriggerObjectClass DetectObject(GameObject Object)
            {
                TriggerObjectClass detected = null;

                if (Object.CompareTag(TagToDetect))
                {
                    detected = this;
                }

                var Identity = Object.GetComponent<IdentityBase>();
                if (Identity != null && Identity.Name.Equals(IdentityToDetect))
                {
                    detected = this;
                }

                if (DetectByComponent && componentToDetect)
                {
                    var TypeA = componentToDetect.GetType();

                    Component[] Components;

                    if (LoopChildrens)
                    {
                        Components = Object.GetComponentsInChildren<Component>();
                    }
                    else
                    {
                        Components = Object.GetComponents<Component>();
                    }

                    foreach (var comp in Components)
                    {
                        var TypeB = comp.GetType();

                        if (TypeA.Equals(TypeB))
                        {
                            detected = this;
                        }
                    }
                }

                return detected;
            }

            public bool CanDetectObject(GameObject Object)
            {
                bool detected = false;

                if (Object.CompareTag(TagToDetect))
                {
                    detected = true;
                }

                var Identity = Object.GetComponent<IdentityBase>();
                if (Identity != null && Identity.Name.Equals(IdentityToDetect))
                {
                    detected = true;
                }

                if (DetectByComponent && componentToDetect)
                {
                    var TypeA = componentToDetect.GetType();

                    Component[] Components;

                    if (LoopChildrens)
                    {
                        Components = Object.GetComponentsInChildren<Component>();
                    }
                    else
                    {
                        Components = Object.GetComponents<Component>();
                    }

                    foreach (var comp in Components)
                    {
                        var TypeB = comp.GetType();

                        if (TypeA.Equals(TypeB))
                        {
                            detected = true;
                        }
                    }
                }

                return detected;
            }

            public bool AddTriggerObject(GameObject TriggerObject)
            {
                if (!TriggeredObjects.Contains(TriggerObject))
                {
                    TriggeredObjects.Add(TriggerObject);
                    return true;
                }

                return false;
            }
            public bool RemoveTriggerObject(GameObject TriggerObject)
            {
                if (TriggeredObjects.Contains(TriggerObject))
                {
                    TriggeredObjects.Remove(TriggerObject);
                    return true;
                }

                return false;
            }
        }

        [System.Serializable]
        public class EnvokeObjectEvent : UnityEvent<GameObject> { }

        #endregion
    } 
}
