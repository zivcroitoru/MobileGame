using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
using UnityEngine;

public class CloudSaveService : ISaveService
{
    private const string CloudKey = "progress";
    private const string LocalKey = "local_save_json";
    private const string DirtyKey = "local_save_dirty";

    [Serializable] private class Entry { public string k; public int v; }
    [Serializable] private class SaveBlob { public int version = 1; public List<Entry> entries = new(); }

    private readonly Dictionary<string, int> _data = new();
    private bool _dirty;
    private bool _isSyncing;
    private int _revision;
    private bool _switchingAccount;
    public bool IsSwitchingAccount => _switchingAccount;
    private const string OwnerKey = "local_save_owner";

    private static bool SignedIn => UnityServices.State ==
        ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn;

    // Never upload local data belonging to a different player.
    private bool MatchesOwner => PlayerPrefs.GetString(OwnerKey, "") ==
        AuthenticationService.Instance.PlayerId;

    public async Task SignInAsync(string username, string password)
    {
        if (_switchingAccount) throw new InvalidOperationException("Account switch in progress");
        if (UnityServices.State != ServicesInitializationState.Initialized)
            throw new InvalidOperationException("Connect to the internet first");
        _switchingAccount = true;
        try
        {
            while (_isSyncing) await Task.Delay(50);
            await PushCoreAsync();
            if (_dirty) throw new InvalidOperationException("Sync current progress before switching accounts");

            if (SignedIn) AuthenticationService.Instance.SignOut();
            await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username.Trim(), password);
            // A different account must start from its own cloud data.
            if (!MatchesOwner)
            {
                _data.Clear();
                _dirty = false;
                PlayerPrefs.SetInt(DirtyKey, 0);
                PlayerPrefs.SetString(OwnerKey, "pending_restore");
                SaveLocal(false);
            }
            await RestoreAccountAsync();
        }
        finally { _switchingAccount = false; }
    }

    private async Task RestoreAccountAsync()
    {
        var items = await Unity.Services.CloudSave.CloudSaveService.Instance.Data.Player
            .LoadAsync(new HashSet<string> { CloudKey });
        _data.Clear();
        if (items.TryGetValue(CloudKey, out var item))
        {
            var cloud = item.Value.GetAs<SaveBlob>();
            if (cloud?.entries != null)
                foreach (var e in cloud.entries) _data[e.k] = e.v;
        }
        _dirty = false;
        PlayerPrefs.SetInt(DirtyKey, 0);
        PlayerPrefs.SetString(OwnerKey, AuthenticationService.Instance.PlayerId);
        SaveLocal(false);
    }

    public CloudSaveService()
    {
        LoadLocal();
        _dirty = PlayerPrefs.GetInt(DirtyKey, 0) == 1;
    }

    public int GetInt(string key, int fallback = 0) => _data.TryGetValue(key, out var v) ? v : fallback;

    public void SetInt(string key, int value)
    {
        _data[key] = value;
        SaveLocal(markDirty: true);
    }

    public void SetInts(string firstKey, int firstValue, string secondKey, int secondValue)
    {
        _data[firstKey] = firstValue;
        _data[secondKey] = secondValue;
        SaveLocal(markDirty: true);
    }

    public async Task LoadAsync()
    {
        if (_switchingAccount || !SignedIn) return;
        // Adopt legacy saves once; never adopt a known different owner's save.
        if (!PlayerPrefs.HasKey(OwnerKey))
        {
            PlayerPrefs.SetString(OwnerKey, AuthenticationService.Instance.PlayerId);
            PlayerPrefs.Save();
        }
        if (!MatchesOwner)
        {
            try { await RestoreAccountAsync(); }
            catch (Exception e) { Debug.LogWarning($"Cloud restore failed: {e.Message}"); }
            return;
        }

        try
        {
            var items = await Unity.Services.CloudSave.CloudSaveService.Instance.Data.Player
                .LoadAsync(new HashSet<string> { CloudKey });

            if (items.TryGetValue(CloudKey, out var item))
            {
                var cloud = item.Value.GetAs<SaveBlob>();
                if (cloud?.entries != null && !_dirty)
                {
                    _data.Clear();
                    foreach (var e in cloud.entries) _data[e.k] = e.v;
                    SaveLocal(markDirty: false);
                }
            }

            if (_dirty) await PushAsync();
        }
        catch (Exception e) { Debug.LogWarning($"Cloud load offline: {e.Message}"); }
    }

    public async Task PushAsync()
    {
        if (_switchingAccount) return;
        await PushCoreAsync();
    }

    private async Task PushCoreAsync()
    {
        // Prevent duplicate uploads and unnecessary requests.
        if (_isSyncing || !_dirty ||
            !SignedIn || !MatchesOwner)
            return;

        _isSyncing = true;
        int savedRevision = _revision;

        try
        {
            var payload = new Dictionary<string, object>
            {
                { CloudKey, ToBlob() }
            };

            await Unity.Services.CloudSave.CloudSaveService
                .Instance.Data.Player.SaveAsync(payload);

            // Clear dirty only if no newer changes exist.
            if (savedRevision == _revision)
            {
                _dirty = false;
                PlayerPrefs.SetInt(DirtyKey, 0);
                PlayerPrefs.Save();
            }

            Debug.Log("Cloud Save: Sync successful");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Cloud sync failed: {e.Message}");
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private SaveBlob ToBlob()
    {
        var blob = new SaveBlob();
        foreach (var kv in _data) blob.entries.Add(new Entry { k = kv.Key, v = kv.Value });
        return blob;
    }

    private void SaveLocal(bool markDirty)
    {
        PlayerPrefs.SetString(LocalKey,
            JsonUtility.ToJson(ToBlob()));

        if (markDirty)
        {
            _revision++;
            _dirty = true;
            PlayerPrefs.SetInt(DirtyKey, 1);
        }

        PlayerPrefs.Save();
    }

    private void LoadLocal()
    {
        var json = PlayerPrefs.GetString(LocalKey, "");
        if (string.IsNullOrEmpty(json)) return;
        var blob = JsonUtility.FromJson<SaveBlob>(json);
        if (blob?.entries == null) return;
        _data.Clear();
        foreach (var e in blob.entries) _data[e.k] = e.v;
    }
}