using System;
using System.Collections.Concurrent;
using GoogleMobileAds.Api;
using UnityEngine;

public class AdMobAdsService : MonoBehaviour, IAdsService
{
    private const string UnitId =
        "ca-app-pub-3940256099942544/5224354917";

    private RewardedAd rewarded;
    private int retries;
    private bool initialized;
    private bool loading;
    private bool showing;

    private readonly ConcurrentQueue<Action> queue = new();

    public bool IsRewardedReady =>
        !showing && rewarded != null && rewarded.CanShowAd();

    public void Initialize()
    {
        if (initialized)
            return;

        initialized = true;

        MobileAds.Initialize(_ =>
            queue.Enqueue(LoadRewarded));
    }

    private void Update()
    {
        // Execute SDK callbacks on Unity's main thread.
        while (queue.TryDequeue(out var action))
            action();
    }

    private void LoadRewarded()
    {
        if (loading || showing)
            return;

        CancelInvoke(nameof(LoadRewarded));

        rewarded?.Destroy();
        rewarded = null;
        loading = true;

        RewardedAd.Load(UnitId, new AdRequest(),
            (ad, error) =>
                queue.Enqueue(() => OnLoaded(ad, error)));
    }

    private void OnLoaded(RewardedAd ad, LoadAdError error)
    {
        loading = false;

        if (error != null || ad == null)
        {
            ad?.Destroy();
            Debug.LogWarning($"Ad load failed: {error}");

            // Retry up to three times.
            if (retries++ < 3)
                Invoke(nameof(LoadRewarded), 30f);

            return;
        }

        retries = 0;
        rewarded = ad;

        ad.OnAdFullScreenContentClosed += () =>
            queue.Enqueue(OnAdFinished);

        ad.OnAdFullScreenContentFailed += error =>
            queue.Enqueue(OnAdFinished);

        Debug.Log("Rewarded ad loaded.");
    }

    public void ShowRewarded(Action onReward)
    {
        if (!IsRewardedReady)
            return;

        showing = true;
        bool rewardGranted = false;

        rewarded.Show(_ =>
            queue.Enqueue(() =>
            {
                if (rewardGranted)
                    return;

                rewardGranted = true;
                onReward?.Invoke();
            }));
    }

    private void OnAdFinished()
    {
        showing = false;
        LoadRewarded();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused && initialized && !loading &&
            !showing && rewarded == null && retries > 3)
        {
            retries = 0;
            LoadRewarded();
        }
    }

    private void OnDestroy()
    {
        CancelInvoke();
        rewarded?.Destroy();
    }
}
