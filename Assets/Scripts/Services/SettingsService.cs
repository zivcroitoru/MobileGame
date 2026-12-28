using UnityEngine;


public class SettingsService : ISettingsService
{
    private const string SoundKey = "sound_on";
    private const string VibrationKey = "vibration_on";
    private const string RemindersKey = "reminders_on";
    private readonly ISaveService _save;

    public SettingsService(ISaveService save)
    {
        _save = save;
        ApplyAudio();
    }
    public bool VibrationOn
    {
        get => _save.GetInt(VibrationKey, 1) == 1;
        set
        {
            _save.SetInt(VibrationKey, value ? 1 : 0);
            _save.SaveNow();
        }
    }

    public bool SoundOn
    {
        get => _save.GetInt(SoundKey, 1) == 1;
        set
        {
            _save.SetInt(SoundKey, value ? 1 : 0);
            ApplyAudio();
        }
    }
    public bool RemindersOn
    {
        get => _save.GetInt(RemindersKey, 0) == 1;
        set
        {
            _save.SetInt(RemindersKey, value ? 1 : 0);
            _save.SaveNow();
        }
    }

    private void ApplyAudio()
    {
        AudioListener.volume = SoundOn ? 1f : 0f;
    }
}