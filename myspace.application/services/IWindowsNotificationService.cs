namespace myspace.application.services
{
    public interface IWindowsNotificationService
    {
        void SendNotification(string title, string message, string notificationId, string group = "myspace-tasks");
        void ScheduleNotification(string title, string message, DateTimeOffset scheduledAt, string notificationId, string group = "myspace-tasks");
        Task CancelNotification(string notificationId, string group = "myspace-tasks");
    }
}
