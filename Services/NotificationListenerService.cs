using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using WinNotificationLogger.Models;

namespace WinNotificationLogger.Services;

public sealed class NotificationListenerService : IDisposable
{
    private readonly UserNotificationListener _listener = UserNotificationListener.Current;
    private bool _isListening;

    public event EventHandler<NotificationEntry>? NotificationAdded;

    public async Task<UserNotificationListenerAccessStatus> RequestAccessAsync()
    {
        return await _listener.RequestAccessAsync();
    }

    public UserNotificationListenerAccessStatus GetAccessStatus()
    {
        return _listener.GetAccessStatus();
    }

    public void Start()
    {
        if (_isListening)
        {
            return;
        }

        _listener.NotificationChanged += OnNotificationChanged;
        _isListening = true;
    }

    public async Task<IReadOnlyList<NotificationEntry>> GetActiveNotificationsAsync()
    {
        var notifications = await _listener.GetNotificationsAsync(NotificationKinds.Toast);

        return notifications
            .OrderByDescending(notification => notification.CreationTime)
            .Select(ToEntrySafely)
            .ToList();
    }

    private void OnNotificationChanged(UserNotificationListener sender, UserNotificationChangedEventArgs args)
    {
        if (args.ChangeKind != UserNotificationChangedKind.Added)
        {
            return;
        }

        try
        {
            var notification = sender.GetNotification(args.UserNotificationId);
            NotificationAdded?.Invoke(this, ToEntrySafely(notification));
        }
        catch (Exception exception)
        {
            NotificationAdded?.Invoke(
                this,
                new NotificationEntry(
                    args.UserNotificationId,
                    "(notificacao sem leitura completa)",
                    "(app desconhecido)",
                    $"{exception.GetType().Name}: {exception.Message}",
                    DateTimeOffset.Now));
        }
    }

    private static NotificationEntry ToEntry(UserNotification notification)
    {
        var textElements = notification.Notification.Visual
            .GetBinding(KnownNotificationBindings.ToastGeneric)?
            .GetTextElements()
            .Select(text => text.Text?.Trim())
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .ToArray() ?? [];

        var title = textElements.FirstOrDefault() ?? "(sem titulo)";
        var body = textElements.Length > 1
            ? string.Join(Environment.NewLine, textElements.Skip(1))
            : "(sem conteudo)";

        var appName = notification.AppInfo?.DisplayInfo?.DisplayName;

        return new NotificationEntry(
            notification.Id,
            title,
            string.IsNullOrWhiteSpace(appName) ? "(app desconhecido)" : appName,
            body,
            notification.CreationTime);
    }

    private static NotificationEntry ToEntrySafely(UserNotification notification)
    {
        try
        {
            return ToEntry(notification);
        }
        catch (Exception exception)
        {
            return new NotificationEntry(
                notification.Id,
                "(notificacao sem leitura completa)",
                "(app desconhecido)",
                $"{exception.GetType().Name}: {exception.Message}",
                notification.CreationTime);
        }
    }

    public void Dispose()
    {
        if (!_isListening)
        {
            return;
        }

        _listener.NotificationChanged -= OnNotificationChanged;
        _isListening = false;
    }
}
