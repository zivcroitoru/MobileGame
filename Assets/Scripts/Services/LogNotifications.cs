using System.Collections;
using UnityEngine;

public class LogNotifications : INotificationService
{
    public bool CanPostReminders => true;

    public void Init()
    {
        Debug.Log("[Notifications] Initialized");
    }

    public IEnumerator AskForPermission()
    {
        Services.Settings.RemindersOn = true;
        Debug.Log("[Notifications] Permission simulated");
        yield break;
    }

    public void ScheduleReminder()
    {
        if (!Services.Settings.RemindersOn) return;
        Debug.Log("[Notifications] Reminder scheduled");
    }

    public void CancelAll()
    {
        Debug.Log("[Notifications] Reminders cancelled");
    }
}
