using System.IO;
using System.Text;
using System.Text.Json;
using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Services.Implementations;

public sealed record SavedChatThread(
    Guid Id,
    string Title,
    DateTime UpdatedAt,
    List<AiChatTurn> Turns);

/// <summary>
/// Kullanıcı bazlı AI Asistan sohbet geçmişini yerel uygulama verilerinde saklar.
/// </summary>
public static class ChatHistoryStore
{
    private const int MaxStoredThreads = 15;

    private static readonly string BaseDirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AkilliAsistan");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public static string GetFilePath(int userId, string? directoryOverride = null)
    {
        string dir = string.IsNullOrWhiteSpace(directoryOverride) ? BaseDirectoryPath : directoryOverride;
        return Path.Combine(dir, $"chats_{userId}.json");
    }

    public static List<SavedChatThread> Load(int userId, string? directoryOverride = null)
    {
        try
        {
            string path = GetFilePath(userId, directoryOverride);
            if (!File.Exists(path))
            {
                return new List<SavedChatThread>();
            }

            string json = File.ReadAllText(path, Encoding.UTF8);
            var loaded = JsonSerializer.Deserialize<List<SavedChatThread>>(json, JsonOptions);
            if (loaded is null)
            {
                return new List<SavedChatThread>();
            }

            return loaded
                .Where(t => t.Id != Guid.Empty && t.Turns is not null && t.Turns.Count > 0)
                .OrderByDescending(t => t.UpdatedAt)
                .Take(MaxStoredThreads)
                .ToList();
        }
        catch
        {
            return new List<SavedChatThread>();
        }
    }

    public static void Save(int userId, IReadOnlyList<SavedChatThread> threads, string? directoryOverride = null)
    {
        try
        {
            string path = GetFilePath(userId, directoryOverride);
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var toSave = threads
                .Where(t => t.Id != Guid.Empty && t.Turns is not null && t.Turns.Count > 0)
                .OrderByDescending(t => t.UpdatedAt)
                .Take(MaxStoredThreads)
                .ToList();

            string json = JsonSerializer.Serialize(toSave, JsonOptions);
            File.WriteAllText(path, json, Encoding.UTF8);
        }
        catch
        {
            // Disk yazımı engellenirse uygulamayı kesme
        }
    }

    public static string BuildTitleFromHistory(IReadOnlyList<AiChatTurn> history)
    {
        string? firstUser = history
            .FirstOrDefault(t => string.Equals(t.Role, "user", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(t.Content))
            ?.Content;

        if (string.IsNullOrWhiteSpace(firstUser))
        {
            return "Yeni Sohbet";
        }

        string singleLine = string.Join(" ", firstUser.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
        return singleLine.Length > 36 ? singleLine[..33].TrimEnd() + "…" : singleLine;
    }
}
