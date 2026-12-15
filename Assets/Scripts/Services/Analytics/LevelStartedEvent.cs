using Unity.Services.Analytics;

public class LevelStartedEvent : Event
{
    public LevelStartedEvent() : base("level_started") { }

    public int LevelNumber
    {
        set { SetParameter("level_number", value); }
    }
}