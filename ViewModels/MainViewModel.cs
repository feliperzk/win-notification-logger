using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using WinNotificationLogger.Models;

namespace WinNotificationLogger.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private string _status = "Solicite permissao para ler as notificacoes do Windows.";
    private string _diagnosticDetails = "";
    private bool _isBusy;
    private bool _isTopmost;

    public ObservableCollection<NotificationEntry> Notifications { get; } = [];

    public string Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }

            _status = value;
            OnPropertyChanged();
        }
    }

    public string DiagnosticDetails
    {
        get => _diagnosticDetails;
        set
        {
            if (_diagnosticDetails == value)
            {
                return;
            }

            _diagnosticDetails = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasDiagnosticDetails));
        }
    }

    public bool HasDiagnosticDetails => !string.IsNullOrWhiteSpace(DiagnosticDetails);

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (_isBusy == value)
            {
                return;
            }

            _isBusy = value;
            OnPropertyChanged();
        }
    }

    public bool IsTopmost
    {
        get => _isTopmost;
        set
        {
            if (_isTopmost == value)
            {
                return;
            }

            _isTopmost = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
