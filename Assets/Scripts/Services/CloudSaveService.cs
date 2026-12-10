using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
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
        if (!AuthenticationService.Instance.IsSignedIn) return;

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
        if (!_dirty || !AuthenticationService.Instance.IsSignedIn) return;

        try
        {
            var payload = new Dictionary<string, object> { { CloudKey, ToBlob() } };
            await Unity.Services.CloudSave.CloudSaveService.Instance.Data.Player.SaveAsync(payload);
            _dirty = false;
            PlayerPrefs.SetInt(DirtyKey, 0);
            PlayerPrefs.Save();
        }
        catch (Exception e) { Debug.LogWarning($"Cloud push failed (stays dirty): {e.Message}"); }
    }

    private SaveBlob ToBlob()
    {
        var blob = new SaveBlob();
        foreach (var kv in _data) blob.entries.Add(new Entry { k = kv.Key, v = kv.Value });
        return blob;
    }

    private void SaveLocal(bool markDirty)
    {
        PlayerPrefs.SetString(LocalKey, JsonUtility.ToJson(ToBlob()));
        if (markDirty) { _dirty = true; PlayerPrefs.SetInt(DirtyKey, 1); }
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