using System.Security.Cryptography;
using System.Text;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using myspace.application.services;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace myspace.screen.Services;

public sealed class WindowsNotificationService : IWindowsNotificationService
{
    private const int WindowsTagLength = 16;

    public void SendNotification(string title, string message, string notificationId, string group = "myspace-tasks")
    {
        ValidateArguments(title, message, notificationId, group);

        var notification = new AppNotificationBuilder()
            .AddArgument("notificationId", notificationId)
            .AddText(title)
            .AddText(message)
            .BuildNotification();

        notification.Tag = CreateTag(notificationId);
        notification.Group = group;
        AppNotificationManager.Default.Show(notification);
    }

    public void ScheduleNotification(
        string title,
        string message,
        DateTimeOffset scheduledAt,
        string notificationId,
        string group = "myspace-tasks")
    {
        ValidateArguments(title, message, notificationId, group);

        if (scheduledAt <= DateTimeOffset.Now)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scheduledAt),
                "The notification must be scheduled for a future date and time.");
        }

        var tag = CreateTag(notificationId);
        var notifier = ToastNotificationManager.CreateToastNotifier();
        RemoveScheduledNotifications(notifier, tag, group);

        var payload = new AppNotificationBuilder()
            .AddArgument("notificationId", notificationId)
            .AddText(title)
            .AddText(message)
            .BuildNotification()
            .Payload;

        var document = new XmlDocument();
        document.LoadXml(payload);

        notifier.AddToSchedule(new ScheduledToastNotification(document, scheduledAt)
        {
            Tag = tag,
            Group = group
        });
    }

    public async Task CancelNotification(string notificationId, string group = "myspace-tasks")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(notificationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        var tag = CreateTag(notificationId);
        var notifier = ToastNotificationManager.CreateToastNotifier();
        RemoveScheduledNotifications(notifier, tag, group);
        await AppNotificationManager.Default.RemoveByTagAndGroupAsync(tag, group);
    }

    private static void RemoveScheduledNotifications(ToastNotifier notifier, string tag, string group)
    {
        var scheduledNotifications = notifier
            .GetScheduledToastNotifications()
            .Where(notification => notification.Tag == tag && notification.Group == group)
            .ToList();

        foreach (var notification in scheduledNotifications)
        {
            notifier.RemoveFromSchedule(notification);
        }
    }

    private static string CreateTag(string notificationId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(notificationId));
        return Convert.ToHexString(hash)[..WindowsTagLength];
    }

    private static void ValidateArguments(string title, string message, string notificationId, string group)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(notificationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);
    }
}
