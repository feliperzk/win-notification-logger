using System.IO;
using System.Text.Json;
using WinNotificationLogger.Models;

namespace WinNotificationLogger.Services;

public sealed class NotificationHistoryStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public NotificationHistoryStore()
    {
        var directoryPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinNotificationLogger");

        Directory.CreateDirectory(directoryPath);
        _filePath = Path.Combine(directoryPath, "notifications.json");
    }

    public async Task<IReadOnlyList<NotificationEntry>> LoadAsync()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        try
        {
            await using var stream = File.OpenRead(_filePath);
            var notifications = await JsonSerializer.DeserializeAsync<List<NotificationEntry>>(stream, SerializerOptions);
            return notifications ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
        catch (IOException)
        {
            return [];
        }
    }

    public async Task SaveAsync(IReadOnlyList<NotificationEntry> notifications)
    {
        var tempFilePath = _filePath + ".tmp";

        await using (var stream = File.Create(tempFilePath))
        {
            await JsonSerializer.SerializeAsync(stream, notifications, SerializerOptions);
        }

        File.Move(tempFilePath, _filePath, true);
    }
}
