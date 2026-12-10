using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.RemoteConfig;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    [SerializeField] private EconomyConfig economyConfig;
    private CloudSaveService _cloudSave;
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
    }

    private async void Start()
    {
        if (economyConfig == null) return;

        bool online = await InitUgsAsync();
        if (online)
        {
            await LoadConfigAsync();
            await _cloudSave.LoadAsync();
        }

        Debug.Log("Bootstrap: services ready");
        SceneManager.LoadScene("Home");
    }

    private async void OnApplicationPause(bool paused)
    {
        if (paused && _cloudSave != null) await _cloudSave.PushAsync();
    }

    private static async Task<bool> InitUgsAsync()
    {
        try
        {
            await UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName("development"));
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"PlayerId: {AuthenticationService.Instance.PlayerId}");
            return true;
        }
        catch (Exception e) { Debug.LogWarning($"Offline: {e.Message}"); return false; }
    }

    private async Task LoadConfigAsync()
    {
        try
        {
            await RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes());
            var rc = RemoteConfigService.Instance.appConfig;
            // Update 3+ EconomyConfig fields here with their current field as the default:
            // economyConfig.someInt = rc.GetInt("some_int", economyConfig.someInt);
        }
        catch (Exception e) { Debug.LogWarning($"Config offline: {e.Message}"); }
    }
}