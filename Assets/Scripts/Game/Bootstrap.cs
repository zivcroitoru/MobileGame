using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    [SerializeField]
    private EconomyConfig economyConfig;
    
    private void Awake()
    {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

        if (economyConfig == null)
        {
            Debug.LogError("Bootstrap: EconomyConfig is missing!");
            return;
        }

        DontDestroyOnLoad(gameObject);

        // Initialize services in dependency order.
        Services.Save = new PlayerPrefsSaveService();
        Services.Config = new ConfigService(economyConfig);
        Services.Settings = new SettingsService(Services.Save);
        // Select platform-specific services.
#if UNITY_ANDROID && !UNITY_EDITOR
        Services.Notifications = new AndroidNotifications();
        Services.Haptics = new AndroidHaptics();
        Services.Ads = gameObject.AddComponent<AdMobAdsService>();
#else
        Services.Notifications = new LogNotifications();
        Services.Haptics = new LogHaptics();
        Services.Ads = gameObject.AddComponent<DummyAdsService>();
#endif

        Services.Ads.Initialize();
        Services.Notifications.Init();
        gameObject.AddComponent<PawSound>();
        // Register application lifecycle callbacks.
        gameObject.AddComponent<AppLifecycle>();

        Debug.Log("Bootstrap: services ready");
        SceneManager.LoadScene("Home");
    }
}
