using UMA.CharacterSystem.Examples;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class UMACharacterZoomCall : MonoBehaviour
{
    public string CustomZoomPointName;

    public UnityEvent OnSelected;
    public UnityEvent OnDeselected;

    private IEnumerator Start()
    {
        while (!UMACharacterZoom.Instance)
        {
            yield return 0;
        }

        var Point = UMACharacterZoom.Instance.GetZoomPoint(CustomZoomPointName);
        if (Point != null)
        {
            Point.OnSelected.AddListener(InvokeSelectedEvent);
            Point.OnDeselected.AddListener(InvokeDelectedEvent);
        }
    }

    public void SetZoom()
    {
        if (UMACharacterZoom.Instance)
        {
            UMACharacterZoom.Instance.SetZoomOnPos(CustomZoomPointName);
        }
    }
    public void ResetZoom()
    {
        if (UMACharacterZoom.Instance)
        {
            UMACharacterZoom.Instance.ResetZoom();
        }
    }

    public void InvokeSelectedEvent()
    {
        OnSelected.Invoke();
    }
    
    public void InvokeDelectedEvent()
    {
        OnDeselected.Invoke();
    }
}
