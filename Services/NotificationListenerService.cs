using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace WinNotificationLogger.Services;

public sealed class NotificationListenerService : IDisposable
{
    private readonly UserNotificationListener _listener = UserNotificationListener.Current;
    private bool _isListening;

    public event EventHandler? NotificationsChanged;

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

    public async Task<IReadOnlyList<Models.NotificationEntry>> GetLatestNotificationsAsync(int limit)
    {
        var notifications = await _listener.GetNotificationsAsync(NotificationKinds.Toast);

        return notifications
            .OrderByDescending(notification => notification.CreationTime)
            .Take(limit)
            .Select(ToEntrySafely)
            .ToList();
    }

    private void OnNotificationChanged(UserNotificationListener sender, UserNotificationChangedEventArgs args)
    {
        if (args.ChangeKind is UserNotificationChangedKind.Added or UserNotificationChangedKind.Removed)
        {
            NotificationsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static Models.NotificationEntry ToEntry(UserNotification notification)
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

        return new Models.NotificationEntry(
            title,
            string.IsNullOrWhiteSpace(appName) ? "(app desconhecido)" : appName,
            body,
            notification.CreationTime);
    }

    private static Models.NotificationEntry ToEntrySafely(UserNotification notification)
    {
        try
        {
            return ToEntry(notification);
        }
        catch (Exception exception)
        {
            return new Models.NotificationEntry(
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
