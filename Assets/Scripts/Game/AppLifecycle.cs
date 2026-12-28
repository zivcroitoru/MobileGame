using UnityEngine;

public class AppLifecycle : MonoBehaviour
{
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            Services.Save?.SaveNow();
            Debug.Log("[Lifecycle] Saved on focus lost");
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            Services.Save?.SaveNow();
            Services.Notifications?.ScheduleReminder();

            Debug.Log("[Lifecycle] Saved on pause");
        }
        else
        {
            Services.Notifications?.CancelAll();

            FindAnyObjectByType<PawPathUI>()?.PauseIfPlaying();
        }
    }
}