#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Android;

public class AndroidHaptics : IHapticsService
{
    private readonly AndroidJavaObject _vibrator;
    private readonly AndroidJavaClass _effects;

    public AndroidHaptics()
    {
        var activity = AndroidApplication.currentActivity;

        _vibrator = activity.Call<AndroidJavaObject>(
            "getSystemService", "vibrator");

        _effects = new AndroidJavaClass(
            "android.os.VibrationEffect");
    }

    public void Play(Haptic kind)
    {
        if (!Services.Settings.VibrationOn)
            return;

        string effectName = kind switch
        {
            Haptic.Tap => "EFFECT_TICK",
            Haptic.Launch => "EFFECT_CLICK",
            Haptic.Win => "EFFECT_HEAVY_CLICK",
            _ => "EFFECT_CLICK"
        };

        int id = _effects.GetStatic<int>(effectName);

        using var effect = _effects.CallStatic<AndroidJavaObject>(
            "createPredefined", id);

        _vibrator.Call("vibrate", effect);
    }
}
#endif