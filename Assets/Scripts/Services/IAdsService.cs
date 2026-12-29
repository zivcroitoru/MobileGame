using System;

public enum RewardedAdState
{
    Unavailable,
    Loading,
    Ready,
    Showing
}

public interface IAdsService
{
    bool IsRewardedReady { get; }
    RewardedAdState RewardedState { get; }

    void Initialize();

    void ShowRewarded(Action onReward);
}