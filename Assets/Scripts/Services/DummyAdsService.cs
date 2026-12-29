using System;
using System.Collections;
using UnityEngine;

public class DummyAdsService : MonoBehaviour, IAdsService
{
    private bool _showing;

    public bool IsRewardedReady { get; private set; }

    public RewardedAdState RewardedState =>
        _showing
            ? RewardedAdState.Showing
            : IsRewardedReady
                ? RewardedAdState.Ready
                : RewardedAdState.Unavailable;

    public void Initialize()
    {
        IsRewardedReady = true;
    }

    public void ShowRewarded(Action onReward)
    {
        if (!IsRewardedReady)
            return;

        IsRewardedReady = false;
        _showing = true;
        StartCoroutine(SimulateAd(onReward));
    }

    private IEnumerator SimulateAd(Action onReward)
    {
        Debug.Log("Dummy ad started");

        yield return new WaitForSecondsRealtime(2f);

        _showing = false;
        onReward?.Invoke();

        Debug.Log("Dummy ad completed");

        IsRewardedReady = true;
    }
}