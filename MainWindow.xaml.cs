using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows;
using Windows.Foundation.Metadata;
using Windows.UI.Notifications.Management;
using WinNotificationLogger.Models;
using WinNotificationLogger.Services;
using WinNotificationLogger.ViewModels;

namespace WinNotificationLogger;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private readonly NotificationListenerService _notificationService = new();
    private readonly NotificationHistoryStore _historyStore = new();
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private readonly List<NotificationEntry> _history = [];

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;

        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
        _notificationService.NotificationAdded += NotificationService_NotificationAdded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadPersistedHistoryAsync();
        await RequestAccessAndRefreshAsync();
    }

    private async void RequestAccessButton_Click(object sender, RoutedEventArgs e)
    {
        await RequestAccessAndRefreshAsync();
    }

    private async Task RequestAccessAndRefreshAsync()
    {
        if (_viewModel.IsBusy)
        {
            return;
        }

        _viewModel.IsBusy = true;
        _viewModel.DiagnosticDetails = "";

        try
        {
            if (!ApiInformation.IsTypePresent("Windows.UI.Notifications.Management.UserNotificationListener"))
            {
                _viewModel.Status = "Este Windows nao oferece a API UserNotificationListener.";
                _viewModel.DiagnosticDetails = "Tipo WinRT ausente: Windows.UI.Notifications.Management.UserNotificationListener";
                return;
            }

            if (!AppIdentityService.HasPackageIdentity(out var packageDetails))
            {
                _viewModel.Status = "Este EXE esta sem identidade de pacote. Para ler notificacoes, instale o app como MSIX com a capability User Notification Listener.";
                _viewModel.DiagnosticDetails =
                    $"Tentativa: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}{Environment.NewLine}" +
                    $"Identidade de pacote: ausente ({packageDetails}){Environment.NewLine}" +
                    "A API do Windows exige Package.appxmanifest com a capability userNotificationListener.";
                return;
            }

            _viewModel.DiagnosticDetails = $"Identidade de pacote: {packageDetails}";

            var accessStatus = await _notificationService.RequestAccessAsync();

            if (accessStatus != UserNotificationListenerAccessStatus.Allowed)
            {
                _viewModel.Status = accessStatus switch
                {
                    UserNotificationListenerAccessStatus.Denied => "Acesso negado. Ative a permissao de notificacoes nas configuracoes do Windows.",
                    UserNotificationListenerAccessStatus.Unspecified => "Permissao ainda nao concedida. Confirme o prompt do Windows para continuar.",
                    _ => $"Acesso indisponivel: {accessStatus}."
                };
                return;
            }

            _notificationService.Start();
            await LoadInitialHistoryAsync();
            _viewModel.Status = $"Monitorando notificacoes. Historico persistente: {_viewModel.Notifications.Count}.";
        }
        catch (Exception exception)
        {
            _viewModel.Status = "Falha ao acessar as notificacoes. Abra os detalhes tecnicos para ver o erro retornado pelo Windows.";
            _viewModel.DiagnosticDetails = FormatException(exception);
        }
        finally
        {
            _viewModel.IsBusy = false;
        }
    }

    private async void NotificationService_NotificationAdded(object? sender, NotificationEntry notification)
    {
        var addTask = await Dispatcher.InvokeAsync(() => AddNotificationFromListenerAsync(notification));
        await addTask;
    }

    private async Task LoadInitialHistoryAsync()
    {
        if (!await _refreshLock.WaitAsync(0))
        {
            return;
        }

        try
        {
            var notifications = await _notificationService.GetActiveNotificationsAsync();

            var hasChanges = false;

            foreach (var notification in notifications.OrderBy(notification => notification.Timestamp))
            {
                hasChanges |= AddToHistoryInMemory(notification);
            }

            if (hasChanges)
            {
                await _historyStore.SaveAsync(_history);
            }

            RefreshVisibleHistory();
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private async Task LoadPersistedHistoryAsync()
    {
        var notifications = await _historyStore.LoadAsync();

        foreach (var notification in notifications.OrderBy(notification => notification.Timestamp))
        {
            AddToHistoryInMemory(notification);
        }

        RefreshVisibleHistory();
    }

    private async Task<bool> AddToHistoryAsync(NotificationEntry notification)
    {
        if (!AddToHistoryInMemory(notification))
        {
            return false;
        }

        await _historyStore.SaveAsync(_history);
        return true;
    }

    private async Task AddNotificationFromListenerAsync(NotificationEntry notification)
    {
        if (await AddToHistoryAsync(notification))
        {
            RefreshVisibleHistory();
        }
    }

    private bool AddToHistoryInMemory(NotificationEntry notification)
    {
        if (_history.Any(item => IsSameNotification(item, notification)))
        {
            return false;
        }

        _history.Add(notification);
        _history.Sort((left, right) => right.Timestamp.CompareTo(left.Timestamp));

        return true;
    }

    private void RefreshVisibleHistory()
    {
        ReplaceItems(_viewModel.Notifications, _history);
        _viewModel.Status = $"Monitorando notificacoes. Historico persistente: {_viewModel.Notifications.Count}.";
    }

    private static bool IsSameNotification(NotificationEntry left, NotificationEntry right)
    {
        return left.Id == right.Id &&
            left.Timestamp == right.Timestamp &&
            left.AppName == right.AppName &&
            left.Title == right.Title;
    }

    private static void ReplaceItems(ObservableCollection<NotificationEntry> target, IReadOnlyList<NotificationEntry> source)
    {
        target.Clear();

        foreach (var item in source)
        {
            target.Add(item);
        }
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _notificationService.Dispose();
        _refreshLock.Dispose();
    }

    private static string FormatException(Exception exception)
    {
        var hresult = Marshal.GetHRForException(exception);
        var message = string.IsNullOrWhiteSpace(exception.Message) ? "(sem mensagem)" : exception.Message;

        return
            $"Tipo: {exception.GetType().FullName}{Environment.NewLine}" +
            $"HRESULT: 0x{hresult:X8}{Environment.NewLine}" +
            $"Mensagem: {message}{Environment.NewLine}" +
            $"Stack:{Environment.NewLine}{exception.StackTrace}";
    }
}
