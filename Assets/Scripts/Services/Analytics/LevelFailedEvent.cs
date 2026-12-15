using Unity.Services.Analytics;

public class LevelFailedEvent : Event
{
    public LevelFailedEvent() : base("level_failed") { }

    public int LevelNumber
    {
        set { SetParameter("level_number", value); }
    }
}