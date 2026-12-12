using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace AkilliAsistan.Desktop.Infrastructure;

/// <summary>
/// Kullanıcının isteğe bağlı girdiği Gemini API anahtarını Windows DPAPI (CurrentUser) ile
/// yerel diskte şifreli saklar; kaynak kodlara veya GitHub'a asla yazılmaz.
/// </summary>
public static class GeminiKeyStore
{
    private static readonly string KeyFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AkilliAsistan",
        "gemini_key.dat");

    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("AkilliAsistan.GeminiKey.v1");

    public static void Save(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Clear();
            return;
        }

        string? dir = Path.GetDirectoryName(KeyFilePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        byte[] plainBytes = Encoding.UTF8.GetBytes(apiKey.Trim());
        byte[] protectedBytes = ProtectedData.Protect(plainBytes, Entropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(KeyFilePath, protectedBytes);
    }

    public static string? TryLoad()
    {
        try
        {
            if (!File.Exists(KeyFilePath))
            {
                return null;
            }

            byte[] protectedBytes = File.ReadAllBytes(KeyFilePath);
            byte[] plainBytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
            string value = Encoding.UTF8.GetString(plainBytes).Trim();
            return string.IsNullOrWhiteSpace(value) ? null : value;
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
            if (File.Exists(KeyFilePath))
            {
                File.Delete(KeyFilePath);
            }
        }
        catch
        {
            // Dosya kilitliyse sessizce geç
        }
    }
}
