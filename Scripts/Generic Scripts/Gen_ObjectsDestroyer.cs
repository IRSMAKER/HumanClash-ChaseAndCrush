using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Gen_ObjectsDestroyer : MonoBehaviour
{
    #region VARIABLES

    [SerializeField] private GameObject[] TargetObjects;
    [SerializeField] private bool DestroyOnAwake;
    [SerializeField] private bool DestroyOnStart;
    [SerializeField] private bool DestroyOnEnable;
    public float Delay;

    private bool Triggered;
    #endregion

    #region INITIALIZATION

    private void Awake()
    {
        if (DestroyOnAwake)
        {
            Triggered = true;
        }
    }

    private void Start()
    {
        if (!DestroyOnAwake && DestroyOnStart)
        {
            Triggered = true;
        }
    }

    private void OnEnable()
    {
        if (DestroyOnEnable)
        {
            Triggered = true;
        }
    }

    #endregion

    #region MAIN UPDATE

    private void Update()
    {
        if (Triggered)
        {
            if (Delay >= 0)
            {
                Delay -= Time.deltaTime;
            }
            else
            {
                DestroyTargetObjects();
                Triggered = false;
            }
        }
    }

    #endregion

    #region METHODS

    public void DestroyTargetObjects()
    {
        foreach (var Object in TargetObjects)
        {
            Destroy(Object);
        }
    }

    #endregion
}
