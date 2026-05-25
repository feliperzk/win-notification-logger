namespace WinNotificationLogger.Models;

public sealed record NotificationEntry(
    uint Id,
    string Title,
    string AppName,
    string Body,
    DateTimeOffset Timestamp);
