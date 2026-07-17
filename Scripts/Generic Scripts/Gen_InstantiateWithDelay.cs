using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Gen_InstantiateWithDelay : MonoBehaviour
{
    #region VARAIBLES

    [SerializeField] private float Delay = 1f;
    [SerializeField] private GameObject ObjectToInstantiate;
    [SerializeField] private Transform InstantiatePoint;
    public bool ActivateOnStart = true;
    public bool DestroySelfAtTheEnd = false;

    [Space(6)]
    public UnityEvent OnTimerEnd;

    private Coroutine TimerCoroutine;

    #endregion

    #region INITIALIZATION

    private void Start()
    {
        if (ActivateOnStart)
        {
            StartTimer();
        }
    }

    #endregion

    #region INSTANTIATE SETUP

    public void InstantiateOnRayHit(RaycastHit hit)
    {
        if (TimerCoroutine != null)
        {
            StopCoroutine(TimerCoroutine);
        }

        if (ObjectToInstantiate)
        {
            var temp = Instantiate(ObjectToInstantiate);
            temp.transform.SetPositionAndRotation(hit.point, hit.transform.rotation);
        }

        if (DestroySelfAtTheEnd)
        {
            Destroy(gameObject);
        }

        OnTimerEnd.Invoke();
    }

    #endregion

    #region TIMER SETUP

    public void StartTimer()
    {
        if (TimerCoroutine != null)
        {
            StopCoroutine(TimerCoroutine);
        }

        TimerCoroutine = StartCoroutine(StartTimerCoroutine(InstantiatePoint));
    }
    IEnumerator StartTimerCoroutine(Transform _InstantiatePoint)
    {
        yield return new WaitForSecondsRealtime(Delay);

        if (ObjectToInstantiate)
        {
            var SpawnPointPosition = _InstantiatePoint ? _InstantiatePoint.position : transform.position;
            var SpawnPointRotation = _InstantiatePoint ? _InstantiatePoint.rotation : transform.rotation;

            var temp = Instantiate(ObjectToInstantiate);
            temp.transform.SetPositionAndRotation(SpawnPointPosition, SpawnPointRotation);
        }

        if (DestroySelfAtTheEnd)
        {
            Destroy(gameObject);
        }

        OnTimerEnd.Invoke();
    }

    public void Stop()
    {
        if (TimerCoroutine != null)
        {
            StopCoroutine(TimerCoroutine);
        }
    }

    #endregion
}
