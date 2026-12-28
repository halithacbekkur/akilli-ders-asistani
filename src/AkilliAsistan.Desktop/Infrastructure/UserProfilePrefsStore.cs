using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text.Json;

namespace AkilliAsistan.Desktop.Infrastructure;

public sealed record UserProfilePrefs(
    string Department,
    string Grade,
    string AvatarColorHex,
    bool HasPhoto);

/// <summary>
/// Kullanıcıya özel bölüm, sınıf, avatar rengi ve profil fotoğrafını yerel olarak saklar.
/// </summary>
public static class UserProfilePrefsStore
{
    public static readonly string[] AvatarPalette =
    {
        "#0F766E", // Deep Teal
        "#0284C7", // Ocean Blue
        "#4F46E5", // Indigo
        "#7C3AED", // Violet
        "#B45309"  // Warm Amber
    };

    private static readonly string BaseDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AkilliAsistan");

    private static readonly Dictionary<int, Image?> PhotoCache = new();

    public static event EventHandler? ProfilePrefsChanged;

    private static string GetPrefsPath(int userId) => Path.Combine(BaseDir, $"profile_prefs_{userId}.json");
    private static string GetPhotoPath(int userId) => Path.Combine(BaseDir, $"avatar_{userId}.png");

    public static UserProfilePrefs Load(int userId)
    {
        try
        {
            string path = GetPrefsPath(userId);
            if (File.Exists(path))
            {
                var parsed = JsonSerializer.Deserialize<UserProfilePrefs>(File.ReadAllText(path));
                if (parsed is not null)
                {
                    bool photoExists = File.Exists(GetPhotoPath(userId));
                    string color = string.IsNullOrWhiteSpace(parsed.AvatarColorHex) ? AvatarPalette[0] : parsed.AvatarColorHex;
                    return parsed with { AvatarColorHex = color, HasPhoto = parsed.HasPhoto && photoExists };
                }
            }
        }
        catch
        {
            // Bozuk dosya durumunda varsayılana dön
        }

        return new UserProfilePrefs("Bilgisayar Mühendisliği", "2. Sınıf", AvatarPalette[0], File.Exists(GetPhotoPath(userId)));
    }

    public static void Save(int userId, UserProfilePrefs prefs)
    {
        try
        {
            Directory.CreateDirectory(BaseDir);
            string json = JsonSerializer.Serialize(prefs, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(GetPrefsPath(userId), json);
            ProfilePrefsChanged?.Invoke(null, EventArgs.Empty);
        }
        catch
        {
            // Yazma hatası uygulamayı durdurmasın
        }
    }

    public static Color GetAvatarColor(int userId)
    {
        try
        {
            return ColorTranslator.FromHtml(Load(userId).AvatarColorHex);
        }
        catch
        {
            return ColorTranslator.FromHtml(AvatarPalette[0]);
        }
    }

    public static Image? TryLoadPhoto(int userId)
    {
        if (PhotoCache.TryGetValue(userId, out var cached))
        {
            return cached;
        }

        string path = GetPhotoPath(userId);
        if (!File.Exists(path))
        {
            PhotoCache[userId] = null;
            return null;
        }

        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var raw = Image.FromStream(fs);
            var copy = new Bitmap(raw);
            PhotoCache[userId] = copy;
            return copy;
        }
        catch
        {
            PhotoCache[userId] = null;
            return null;
        }
    }

    public static void SavePhoto(int userId, string sourceImagePath)
    {
        Directory.CreateDirectory(BaseDir);
        string destPath = GetPhotoPath(userId);

        using (var src = Image.FromFile(sourceImagePath))
        {
            int side = Math.Min(src.Width, src.Height);
            int srcX = (src.Width - side) / 2;
            int srcY = (src.Height - side) / 2;

            using var cropped = new Bitmap(192, 192, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(cropped))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, new Rectangle(0, 0, 192, 192), new Rectangle(srcX, srcY, side, side), GraphicsUnit.Pixel);
            }

            if (PhotoCache.TryGetValue(userId, out var old))
            {
                old?.Dispose();
                PhotoCache.Remove(userId);
            }

            cropped.Save(destPath, ImageFormat.Png);
        }

        var current = Load(userId);
        Save(userId, current with { HasPhoto = true });
    }

    public static void RemovePhoto(int userId)
    {
        if (PhotoCache.TryGetValue(userId, out var old))
        {
            old?.Dispose();
            PhotoCache.Remove(userId);
        }

        try
        {
            string path = GetPhotoPath(userId);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Dosya silinemezse sessizce devam et
        }

        var current = Load(userId);
        Save(userId, current with { HasPhoto = false });
    }

    public static void DrawCircularAvatar(
        Graphics g,
        RectangleF bounds,
        int? userId,
        string initials,
        Font font)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        Image? photo = userId.HasValue ? TryLoadPhoto(userId.Value) : null;
        if (photo is not null)
        {
            using var prevClip = g.Clip;
            using var clipPath = new GraphicsPath();
            clipPath.AddEllipse(bounds);
            g.SetClip(clipPath, CombineMode.Intersect);
            g.DrawImage(photo, bounds);
            g.Clip = prevClip;

            using var ring = new Pen(Color.FromArgb(75, 255, 255, 255), 1.2f);
            g.DrawEllipse(ring, bounds);
            return;
        }

        Color fill = userId.HasValue ? GetAvatarColor(userId.Value) : ColorTranslator.FromHtml(AvatarPalette[0]);
        using (var brush = new SolidBrush(fill))
        {
            g.FillEllipse(brush, bounds);
        }

        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var textBrush = new SolidBrush(Color.White);
        using var sf = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        g.DrawString(initials, font, textBrush, bounds, sf);
    }
}
