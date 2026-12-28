using System.Collections;

public interface INotificationService
{
    void Init();
    IEnumerator AskForPermission();
    void ScheduleReminder();
    void CancelAll();
}