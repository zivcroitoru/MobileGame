using UnityEngine;

public class LogHaptics : IHapticsService
{
    public void Play(Haptic kind)
    {
        if (!Services.Settings.VibrationOn)
            return;

        Debug.Log($"[Haptics] {kind}");
    }
}