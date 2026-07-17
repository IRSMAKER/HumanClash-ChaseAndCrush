using System.Collections.Generic;
using UMA.CharacterSystem.Examples;
using UnityEngine;
using UnityEngine.Events;

public class UMACharacterZoom : MonoBehaviour
{
    #region VARIABLES

    [SerializeField] Camera _UMA_Camera;
    public List<ZoomPointClass> ZoomPoints = new List<ZoomPointClass>();
    public ZoomPointClass CurrentZoomPoint = new ZoomPointClass();

    [Header("DEBUG")]
    public bool InitializeOnStart;
    public bool UseWorldPosition;
    public float Movementlerp = 10;
    public float Rotationlerp = 10;
    [SerializeField] private bool UseZoomOffset = false;
    public Vector3 ZoomOffset;
    public Vector3 TargetPosition;
    public Vector3 TargetRotation;
    public UnityEvent OnZoomReset;
    public UnityEvent OnZoomSet;

    private Vector3 initCameraPosition;
    private Vector3 initCameraRotation;

    #endregion

    #region PROPERTIES

    private static UMACharacterZoom instance;
    public static UMACharacterZoom Instance
    {
        get
        {
            if (!instance)
            {
                instance = FindFirstObjectByType<UMACharacterZoom>();
            }

            return instance;
        }
    }
    public Camera UMA_Camera
    {
        get { return _UMA_Camera; }
        set
        {
            _UMA_Camera = value;
            TargetPosition = initCameraPosition;
        }
    }

    #endregion

    #region CONTEXT MENUES

#if UNITY_EDITOR
    [ContextMenu("Update Settings")]
    public void UpdateSettings()
    {
        foreach (var zoomPoint in ZoomPoints)
        {
            zoomPoint.Position = new Vector3(-0.2f, zoomPoint.Position.y+0.5f, zoomPoint.Position.z-0.1f);
            zoomPoint.Rotation = new Vector3(60, 180, zoomPoint.Rotation.z);
        }
    }

#endif

#endregion

    #region INITIALIZATION

    private void Start()
    {
        if (InitializeOnStart)
        {
            Initialize();
        }
    }

    private void Initialize()
    {
        TargetPosition = initCameraPosition = _UMA_Camera.transform.position;
        TargetRotation = initCameraRotation = _UMA_Camera.transform.position;

        if (CurrentZoomPoint.Names.Length > 0)
        {
            SetZoomOnPos(CurrentZoomPoint.Names[0]);
        }

        if(!UseZoomOffset) Debug.Log("");
    }

    #endregion

    #region METHODS

    public void ResetZoom() 
    { 
        TargetPosition = initCameraPosition;
        TargetRotation = initCameraRotation;


        OnZoomReset.Invoke(); 
    }

    public ZoomPointClass GetZoomPoint(string slot)
    {
        foreach (var point in ZoomPoints)
        {
            if (point.Equals(slot))
            {
                return point;
            }
        }

        return null;
    }

    public void SetZoomOffset(Vector3 offset)
    {
        UseZoomOffset = true;
        ZoomOffset = offset;
    }

    public void DisableZoomOffset()
    {
        UseZoomOffset = false;
    }

    public void SetZoomOnPos(string slot, bool invokeEvents)
    {
        bool forceReturn = false;
        var slotFound = false;

        if (CurrentZoomPoint != null)
        {
            forceReturn = CurrentZoomPoint.Equals(slot);
        }

        if (forceReturn) return;

        foreach (var point in ZoomPoints)
        {
            if (point.Equals(slot))
            {
                slotFound = true;

                if (invokeEvents)
                {
                    if (CurrentZoomPoint != null)
                    {
                        CurrentZoomPoint.OnDeselected.Invoke();
                    }
                }

                var Pos = point.Position;

                if (point.PointToLink)
                {
                    var X = point.Position.x;
                    var Y = point.PointToLink.position.y;
                    var Z = point.Position.z;

                    Pos = new Vector3(X, Y, Z);
                }

                Pos += point.PositionOffset + ZoomOffset;

                TargetPosition = Pos;
                TargetRotation = point.Rotation;

                CurrentZoomPoint = point;

                if (invokeEvents)
                {
                    CurrentZoomPoint.OnSelected.Invoke();
                }
            }
        }

        if (slotFound)
        {
            OnZoomSet.Invoke(); 
        }
    } 

    public void SetZoomOnPos(string slot)
    {
        if (string.IsNullOrEmpty(slot)) return;

        var slotFound = false;

        foreach (var point in ZoomPoints)
        {
            if (point.Equals(slot))
            {
                slotFound = true;

                if (CurrentZoomPoint != null)
                {
                    CurrentZoomPoint.OnDeselected.Invoke();
                }

                var Pos = point.Position + point.PositionOffset + ZoomOffset;

                if (point.PointToLink)
                {
                    var X = point.Position.x;
                    var Y = point.PointToLink.position.y;
                    var Z = point.Position.z;

                    Pos = new Vector3(X, Y, Z);
                }

                TargetPosition = Pos;
                TargetRotation = point.Rotation;

                CurrentZoomPoint = point;

                CurrentZoomPoint.OnSelected.Invoke();
            }
        }

        if (slotFound)
        {
            OnZoomSet.Invoke();
        }
    }

    #endregion

    #region MAIN UPDATE

    private void Update()
    {
        if (UseWorldPosition)
        {
            UMA_Camera.transform.position = Vector3.Slerp(UMA_Camera.transform.position, TargetPosition, Movementlerp * 0.15f * Time.deltaTime);
            UMA_Camera.transform.eulerAngles = Vector3.Slerp(UMA_Camera.transform.eulerAngles, TargetRotation, Rotationlerp * Time.deltaTime);
        }
        else
        {
            UMA_Camera.transform.localPosition = Vector3.Slerp(UMA_Camera.transform.localPosition, TargetPosition, Movementlerp * 0.15f * Time.deltaTime);
            UMA_Camera.transform.localEulerAngles = Vector3.Slerp(UMA_Camera.transform.localEulerAngles, TargetRotation, Rotationlerp * Time.deltaTime);
        }
    } 

    #endregion

    #region SUB CLASSES

    [System.Serializable]
    public class ZoomPointClass
    {
        public string Name;
        public string[] Names;
        public Vector3 Position;
        public Vector3 PositionOffset;
        public Vector3 Rotation;
        public Transform PointToLink;

        public UnityEvent OnSelected;
        public UnityEvent OnDeselected;

        public bool Contains(string slotName)
        {
            bool contains = false;
            foreach (string str in Names)
                if (slotName.ToLower().Contains(str.ToLower()))
                    contains = true;
            return contains;
        }
        public bool Equals(string slotName)
        {
            bool contains = false;
            foreach (string str in Names)
                if (slotName.ToLower().Equals(str.ToLower()))
                    contains = true;
            return contains;
        }
    } 

    #endregion
}
