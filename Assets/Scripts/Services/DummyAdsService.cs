using System;
using System.Collections;
using UnityEngine;

public class DummyAdsService : MonoBehaviour, IAdsService
{
    public bool IsRewardedReady { get; private set; }

    public void Initialize()
    {
        IsRewardedReady = true;
    }

    public void ShowRewarded(Action onReward)
    {
        if (!IsRewardedReady)
            return;

        IsRewardedReady = false;
        StartCoroutine(SimulateAd(onReward));
    }

    private IEnumerator SimulateAd(Action onReward)
    {
        Debug.Log("Dummy ad started");

        yield return new WaitForSecondsRealtime(2f);

        onReward?.Invoke();

        Debug.Log("Dummy ad completed");

        IsRewardedReady = true;
    }
}