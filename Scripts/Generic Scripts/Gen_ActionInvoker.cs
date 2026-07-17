using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class Gen_ActionInvoker : MonoBehaviour
    {
        #region VARIABLES

        public float InvokeAfterSeconds = 1f;
        public bool InvokeOnStart = false;

        public UnityEvent OnInvoked = new UnityEvent();

        #endregion

        #region PROPERTIES



        #endregion

        #region CONTEXT MENUS



        #endregion

        #region INITIALIZATION

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            if (InvokeOnStart)
            {
                OnInvoked.Invoke();
            }
        }

        #endregion

        #region MAIN UPDATES

        // Update is called once per frame
        void Update()
        {
            
        }

        #endregion

        #region GETTERS AND SETTERS

        #region GETTERS


        #endregion

        #region SETTERS



        #endregion

        #endregion

        #region HELPER METHODS

        public void InvokeAction()
        {
            StartCoroutine(InvokeActionCoroutine());
        }

        private IEnumerator InvokeActionCoroutine()
        {
            yield return new WaitForSecondsRealtime(InvokeAfterSeconds);

            OnInvoked.Invoke();
        }

        #endregion

	    #region SUB CLASSES

	
	    #endregion
    }
}
