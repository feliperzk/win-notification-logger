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
    private const int NotificationLimit = 15;

    private readonly MainViewModel _viewModel = new();
    private readonly NotificationListenerService _notificationService = new();
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;

        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
        _notificationService.NotificationsChanged += NotificationService_NotificationsChanged;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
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
            await RefreshNotificationsAsync();
            _viewModel.Status = $"Monitorando notificacoes. Exibindo {_viewModel.Notifications.Count} de {NotificationLimit}.";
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

    private async void NotificationService_NotificationsChanged(object? sender, EventArgs e)
    {
        await Dispatcher.InvokeAsync(RefreshNotificationsAsync);
    }

    private async Task RefreshNotificationsAsync()
    {
        if (!await _refreshLock.WaitAsync(0))
        {
            return;
        }

        try
        {
            var notifications = await _notificationService.GetLatestNotificationsAsync(NotificationLimit);
            ReplaceItems(_viewModel.Notifications, notifications);
            _viewModel.Status = $"Monitorando notificacoes. Exibindo {_viewModel.Notifications.Count} de {NotificationLimit}.";
        }
        finally
        {
            _refreshLock.Release();
        }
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
