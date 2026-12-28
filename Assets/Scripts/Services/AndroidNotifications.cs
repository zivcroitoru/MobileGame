#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using Unity.Notifications.Android;

public class AndroidNotifications : INotificationService
{
    private const string ChannelId = "reminders";

    public bool CanPostReminders =>
        AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed &&
        AndroidNotificationCenter.GetNotificationChannel(ChannelId).Enabled;

    public void Init()
    {
        // Register the notification channel.
        AndroidNotificationCenter.RegisterNotificationChannel(
            new AndroidNotificationChannel(
                ChannelId,
                "Reminders",
                "Return to Paw Path",
                Importance.Default));
    }

    public IEnumerator AskForPermission()
    {
        var request = new PermissionRequest();

        while (request.Status == PermissionStatus.RequestPending)
            yield return null;

        Services.Settings.RemindersOn = request.Status == PermissionStatus.Allowed && CanPostReminders;
    }

public void ScheduleReminder()
{
    CancelAll();

    if (!Services.Settings.RemindersOn || !CanPostReminders)
        return;

    var notification = new AndroidNotification
    {
        Title = "Your cat is waiting!",
        Text = "Ready for another Paw Path adventure?",
        FireTime = AwakeHours(DateTime.Now.AddHours(24)),
        SmallIcon = "paw_icon"
    };

    AndroidNotificationCenter.SendNotification(
        notification, ChannelId);
}

    private DateTime AwakeHours(DateTime time)
    {
        if (time.Hour < 9)
            return time.Date.AddHours(9);

        if (time.Hour >= 22)
            return time.Date.AddDays(1).AddHours(9);

        return time;
    }

    public void CancelAll()
    {
        AndroidNotificationCenter.CancelAllNotifications();
    }
}
#endif
