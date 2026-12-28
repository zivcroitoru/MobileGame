using System.Collections;

public interface INotificationService
{
    bool CanPostReminders { get; }
    void Init();
    IEnumerator AskForPermission();
    void ScheduleReminder();
    void CancelAll();
}
