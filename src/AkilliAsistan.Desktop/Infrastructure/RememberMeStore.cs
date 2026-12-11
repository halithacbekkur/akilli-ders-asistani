using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AkilliAsistan.Desktop.Infrastructure;

public sealed record SavedSessionData(int UserId, string Email, string FullName);

/// <summary>
/// "Beni hatırla" oturum bilgisini Windows DPAPI (CurrentUser) ile şifreleyerek yerel diskte saklar.
/// </summary>
public static class RememberMeStore
{
    private static readonly string SessionFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AkilliAsistan",
        "session.dat");

    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("AkilliAsistan.DPAPI.v1");

    public static void Save(SavedSessionData data)
    {
        string? dir = Path.GetDirectoryName(SessionFilePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        byte[] plainBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(data));
        byte[] protectedBytes = ProtectedData.Protect(plainBytes, Entropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(SessionFilePath, protectedBytes);
    }

    public static SavedSessionData? TryLoad()
    {
        try
        {
            if (!File.Exists(SessionFilePath))
            {
                return null;
            }

            byte[] protectedBytes = File.ReadAllBytes(SessionFilePath);
            byte[] plainBytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<SavedSessionData>(Encoding.UTF8.GetString(plainBytes));
        }
        catch
        {
            Clear();
            return null;
        }
    }

    public static void Clear()
    {
        try
        {
            if (File.Exists(SessionFilePath))
            {
                File.Delete(SessionFilePath);
            }
        }
        catch
        {
            // Dosya kilitliyse sessizce geç
        }
    }
}
