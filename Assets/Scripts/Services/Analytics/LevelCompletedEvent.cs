using Unity.Services.Analytics;

public class LevelCompletedEvent : Unity.Services.Analytics.Event
{
    public LevelCompletedEvent() : base("level_completed") { }

    public int LevelNumber
    {
        set { SetParameter("level_number", value); }
    }

    public int Reward
    {
        set { SetParameter("reward", value); }
    }
}