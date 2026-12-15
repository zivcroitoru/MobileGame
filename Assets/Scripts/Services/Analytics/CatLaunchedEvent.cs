using Unity.Services.Analytics;

public class CatLaunchedEvent : Event
{
    public CatLaunchedEvent() : base("cat_launched") { }

    public int LevelNumber
    {
        set { SetParameter("level_number", value); }
    }
}