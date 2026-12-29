public static class Services
{
    public static ISaveService Save { get; set; }
    public static IConfigService Config { get; set; }
    public static ISettingsService Settings { get; set; }
    public static INotificationService Notifications { get; set; }
    public static IHapticsService Haptics { get; set; }
    public static IAdsService Ads { get; set; }
}