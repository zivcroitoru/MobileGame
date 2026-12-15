using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.RemoteConfig;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UnityConsent;

public class Bootstrap : MonoBehaviour
{
    [SerializeField] private EconomyConfig economyConfig;
    private CloudSaveService _cloudSave;
    
    private bool _onlineReady;
    private bool _syncRunning;
    private float _nextSyncTime;
    
    private struct UserAttributes { }
    private struct AppAttributes { }

    private void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        if (economyConfig == null) { Debug.LogError("Bootstrap: EconomyConfig is missing!"); return; }
        DontDestroyOnLoad(gameObject);

        _cloudSave = new CloudSaveService();
        Services.Save = _cloudSave;
        Services.Config = new ConfigService(economyConfig);
        Services.Settings = new SettingsService(Services.Save);
        Services.Analytics = new UgsAnalytics();
    }

    private async void Start()
    {
        if (economyConfig == null) return;

        _syncRunning = true;

        if (Application.internetReachability !=
            NetworkReachability.NotReachable)
        {
            _onlineReady = await InitUgsAsync();

            if (_onlineReady)
            {
                await LoadConfigAsync();
                await _cloudSave.LoadAsync();
            }
        }

        _syncRunning = false;

        Debug.Log("Bootstrap: services ready");
        SceneManager.LoadScene("Home");
    }
    private async void Update()
    {
        if (_cloudSave == null || _syncRunning)
            return;

        if (Time.unscaledTime < _nextSyncTime)
            return;

        _nextSyncTime = Time.unscaledTime + 5f;

        if (Application.internetReachability ==
            NetworkReachability.NotReachable)
            return;

        _syncRunning = true;

        try
        {
            if (!_onlineReady ||
                !AuthenticationService.Instance.IsSignedIn)
            {
                _onlineReady = await InitUgsAsync();

                if (!_onlineReady) return;

                await LoadConfigAsync();
                await _cloudSave.LoadAsync();
            }

            await _cloudSave.PushAsync();
        }
        finally
        {
            _syncRunning = false;
        }
    }

    private async void OnApplicationPause(bool paused)
    {
        if (paused && _cloudSave != null &&
            _onlineReady && !_syncRunning)
        {
            await _cloudSave.PushAsync();
        }
    }

    private static async Task<bool> InitUgsAsync()
    {
        try
        {
            if (UnityServices.State !=
                ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync(
                    new InitializationOptions()
                        .SetEnvironmentName("development"));
            }

            // Grant analytics consent for development testing.
            EndUserConsent.SetConsentState(new ConsentState
            {
                AnalyticsIntent = ConsentStatus.Granted
            });

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();

            Debug.Log($"PlayerId: {AuthenticationService.Instance.PlayerId}");

            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Offline: {e.Message}");
            return false;
        }
    }

    private async Task LoadConfigAsync()
    {
        try
        {
            await RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes());
            var rc = RemoteConfigService.Instance.appConfig;
            economyConfig.winReward =
                rc.GetInt("win_reward", economyConfig.winReward);

            economyConfig.loseReward =
                rc.GetInt("lose_reward", economyConfig.loseReward);

            economyConfig.rewardBonusPerLevel =
                rc.GetInt("reward_bonus_per_level",
                    economyConfig.rewardBonusPerLevel);
            
            if (!string.IsNullOrEmpty(rc.assignmentId))
            {
                Services.Analytics.ConfigAssigned(
                    rc.assignmentId,
                    economyConfig.winReward);
            }

            Debug.Log($"Remote Config: Win={economyConfig.winReward}, " +
                      $"Lose={economyConfig.loseReward}, " +
                      $"Bonus={economyConfig.rewardBonusPerLevel}");
        }
        catch (Exception e) { Debug.LogWarning($"Config offline: {e.Message}"); }
    }
}