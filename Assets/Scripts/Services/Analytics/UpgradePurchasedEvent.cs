using Unity.Services.Analytics;

public class UpgradePurchasedEvent : Event
{
    public UpgradePurchasedEvent() : base("upgrade_purchased") { }

    public int UpgradeLevel
    {
        set { SetParameter("upgrade_level", value); }
    }

    public int Price
    {
        set { SetParameter("price", value); }
    }
}