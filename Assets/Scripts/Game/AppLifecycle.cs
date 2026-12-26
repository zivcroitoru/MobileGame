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
            Debug.Log("[Lifecycle] Saved on pause");
        }
        else
        {
            // Pause the active level on return.
            FindAnyObjectByType<PawPathUI>()?.PauseIfPlaying();
        }
    }
}