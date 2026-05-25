namespace WinNotificationLogger.Models;

public sealed record NotificationEntry(
    string Title,
    string AppName,
    string Body,
    DateTimeOffset Timestamp);
