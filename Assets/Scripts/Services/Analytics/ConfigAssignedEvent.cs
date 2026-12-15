using Unity.Services.Analytics;

public class ConfigAssignedEvent : Event
{
    public ConfigAssignedEvent() : base("config_assigned") { }

    public string AssignmentId
    {
        set { SetParameter("assignment_id", value); }
    }

    public int WinReward
    {
        set { SetParameter("win_reward", value); }
    }
}