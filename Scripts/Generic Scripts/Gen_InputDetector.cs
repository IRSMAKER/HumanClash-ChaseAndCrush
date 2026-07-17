using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Gen_InputDetector : MonoBehaviour
{
    #region VARIABLES
    [Header("BUTTONS")]
    public KeyCode Key;
    public Type ButtonType;

    [Header("SETTINGS")]
    public bool CanDetect = true;

    [Header("EVENTS")]
    public UnityEvent OnContinousPress;
    public UnityEvent OnPressed;
    public UnityEvent OnReleased;

    public enum Type
    {
        ContinousPress, Pressed, Released
    }

    #endregion

    #region MAIN UPDATE

    private void Update()
    {
        if (CanDetect)
        {
            CheckInput();
        }
    }

    #endregion

    #region METHODS

    public void SetCanDetectState(bool can)
    {
        CanDetect = can;
    }

    public bool CheckInput()
    {
        switch (ButtonType)
        {
            case Type.ContinousPress:

                if (Input.GetKey(Key))
                {
                    OnContinousPress.Invoke();

                    return true;
                }

                break;
            case Type.Pressed:

                if (Input.GetKeyDown(Key))
                {
                    OnContinousPress.Invoke();

                    return true;
                }

                break;
            case Type.Released:

                if (Input.GetKeyUp(Key))
                {
                    OnContinousPress.Invoke();

                    return true;
                }

                break;
            default:
                break;
        }

        return false;
    }

    #endregion
}
