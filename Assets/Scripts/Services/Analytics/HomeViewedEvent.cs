using Unity.Services.Analytics;

public class HomeViewedEvent : Event
{
    public HomeViewedEvent() : base("home_viewed") { }

    public int UnlockedLevel
    {
        set { SetParameter("unlocked_level", value); }
    }
}