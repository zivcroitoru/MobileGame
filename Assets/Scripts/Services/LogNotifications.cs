using System.Collections;
using UnityEngine;

public class LogNotifications : INotificationService
{
    public void Init()
    {
        Debug.Log("[Notifications] Initialized");
    }

    public IEnumerator AskForPermission()
    {
        Debug.Log("[Notifications] Permission simulated");
        yield break;
    }

    public void ScheduleReminder()
    {
        Debug.Log("[Notifications] Reminder scheduled");
    }

    public void CancelAll()
    {
        Debug.Log("[Notifications] Reminders cancelled");
    }
}