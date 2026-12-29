using System;

public interface IAdsService
{
    bool IsRewardedReady { get; }

    void Initialize();

    void ShowRewarded(Action onReward);
}