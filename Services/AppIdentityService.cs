using Windows.ApplicationModel;

namespace WinNotificationLogger.Services;

public static class AppIdentityService
{
    public static bool HasPackageIdentity(out string details)
    {
        try
        {
            details = Package.Current.Id.FullName;
            return true;
        }
        catch (Exception exception)
        {
            details = $"{exception.GetType().Name}: {exception.Message}";
            return false;
        }
    }
}
