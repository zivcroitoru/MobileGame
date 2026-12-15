public interface IAnalyticsService
{
    void HomeViewed(int unlockedLevel);
    void LevelStarted(int level);
    void CatLaunched(int level);
    void LevelCompleted(int level, int reward);
    void LevelFailed(int level);
    void UpgradePurchased(int upgradeLevel, int price);
    void ConfigAssigned(string assignmentId, int winReward);
}