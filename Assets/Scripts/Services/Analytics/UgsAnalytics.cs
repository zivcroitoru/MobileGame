using Unity.Services.Analytics;
using Unity.Services.Core;

public class UgsAnalytics : IAnalyticsService
{
    // Send events only after UGS initialization.
    private void Record(Event analyticsEvent)
    {
        if (UnityServices.State !=
            ServicesInitializationState.Initialized)
        {
            UnityEngine.Debug.LogWarning("Analytics not initialized");
            return;
        }

        AnalyticsService.Instance.RecordEvent(analyticsEvent);

        UnityEngine.Debug.Log(
            $"Analytics recorded: {analyticsEvent.GetType().Name}");

        // Immediate upload for debugging.
        AnalyticsService.Instance.Flush();
    }

    public void HomeViewed(int unlockedLevel)
    {
        Record(new HomeViewedEvent
        {
            UnlockedLevel = unlockedLevel
        });
    }

    public void LevelStarted(int level)
    {
        Record(new LevelStartedEvent
        {
            LevelNumber = level
        });
    }

    public void CatLaunched(int level)
    {
        Record(new CatLaunchedEvent
        {
            LevelNumber = level
        });
    }

    public void LevelCompleted(int level, int reward)
    {
        Record(new LevelCompletedEvent
        {
            LevelNumber = level,
            Reward = reward
        });
    }

    public void LevelFailed(int level)
    {
        Record(new LevelFailedEvent
        {
            LevelNumber = level
        });
    }

    public void UpgradePurchased(int upgradeLevel, int price)
    {
        Record(new UpgradePurchasedEvent
        {
            UpgradeLevel = upgradeLevel,
            Price = price
        });
    }

    public void ConfigAssigned(string assignmentId, int winReward)
    {
        Record(new ConfigAssignedEvent
        {
            AssignmentId = assignmentId,
            WinReward = winReward
        });
    }
}