using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Forms;
using AkilliAsistan.Desktop.Infrastructure;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.Interfaces;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace AkilliAsistan.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main(string[] startupArgs)
    {
        ApplicationConfiguration.Initialize();
        DesignSystem.Initialize();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) => HandleException(args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                HandleException(ex);
            }
        };

        using var serviceProvider = ServiceRegistration.BuildServiceProvider();

        if (startupArgs.Any(a => string.Equals(a, "--seed-demo", StringComparison.OrdinalIgnoreCase)))
        {
            string report = DemoDataSeeder.SeedAsync(serviceProvider).GetAwaiter().GetResult();
            Console.WriteLine(report);
            return;
        }

        int exportIdx = Array.FindIndex(startupArgs, a => string.Equals(a, "--export-pdf", StringComparison.OrdinalIgnoreCase));
        if (exportIdx >= 0 && exportIdx + 1 < startupArgs.Length)
        {
            string outPath = startupArgs[exportIdx + 1];
            using var scope = serviceProvider.CreateScope();
            var pdfService = scope.ServiceProvider.GetRequiredService<IAcademicReportPdfService>();
            var saved = RememberMeStore.TryLoad();
            int userId = saved?.UserId ?? 1;
            string created = pdfService.ExportToFileAsync(userId, DateTime.Now, outPath).GetAwaiter().GetResult();
            Console.WriteLine($"PDF oluşturuldu: {created}");
            return;
        }

        int capIdx = Array.FindIndex(startupArgs, a => string.Equals(a, "--capture-screens", StringComparison.OrdinalIgnoreCase));
        if (capIdx >= 0 && capIdx + 1 < startupArgs.Length)
        {
            CaptureApplicationScreens(serviceProvider, startupArgs[capIdx + 1]);
            return;
        }

        using (var checkScope = serviceProvider.CreateScope())
        {
            if (checkScope.ServiceProvider.GetService<IAuthService>() is null)
            {
                XtraMessageBox.Show(
                    "Veritabanı bağlantı dizesi henüz yapılandırılmamış.\n\n" +
                    $"1. Kurulum klasöründeki ({AppContext.BaseDirectory}) 'appsettings.example.json' dosyasını 'appsettings.json' olarak kopyalayın ve 'DefaultConnection' alanına PostgreSQL bağlantı dizenizi yazın.\n" +
                    "2. Alternatif olarak 'DATABASE_URL' ortam değişkenini tanımlayıp uygulamayı yeniden başlatın.",
                    "Veritabanı Yapılandırması Gerekli",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
        }

        bool tryAutoLogin = true;
        while (true)
        {
            bool authenticated = false;

            if (tryAutoLogin)
            {
                tryAutoLogin = false;
                authenticated = TryRestoreRememberedSession(serviceProvider);
            }

            if (!authenticated)
            {
                using var authScope = serviceProvider.CreateScope();
                var authForm = authScope.ServiceProvider.GetRequiredService<AuthForm>();
                if (authForm.ShowDialog() != DialogResult.OK)
                {
                    break;
                }
            }

            using var mainScope = serviceProvider.CreateScope();
            var mainForm = mainScope.ServiceProvider.GetRequiredService<MainForm>();
            Application.Run(mainForm);

            if (!mainForm.LogoutRequested)
            {
                break;
            }
        }
    }

    private static bool TryRestoreRememberedSession(IServiceProvider serviceProvider)
    {
        var saved = RememberMeStore.TryLoad();
        if (saved is null)
        {
            return false;
        }

        try
        {
            using var scope = serviceProvider.CreateScope();
            var authService = scope.ServiceProvider.GetService<IAuthService>();
            var session = scope.ServiceProvider.GetRequiredService<IUserSession>();
            if (authService is null)
            {
                return false;
            }

            var profile = authService.GetProfileAsync(saved.UserId).GetAwaiter().GetResult();
            session.SetUser(profile.Id, profile.Email, profile.FullName);
            return true;
        }
        catch
        {
            RememberMeStore.Clear();
            return false;
        }
    }

    private static void HandleException(Exception ex)
    {
        string message = ex is DomainException
            ? ex.Message
            : "Beklenmeyen bir işlem hatası oluştu. Lütfen tekrar deneyin.";

        XtraMessageBox.Show(message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);

    private static void SaveFormScreenshot(Form form, string filePath)
    {
        if (!form.Visible) form.Show();
        if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
        form.Activate();
        form.BringToFront();
        Application.DoEvents();
        form.Refresh();
        Application.DoEvents();

        using var bmp = new Bitmap(form.Width, form.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            IntPtr hdc = g.GetHdc();
            PrintWindow(form.Handle, hdc, 2);
            g.ReleaseHdc(hdc);
        }
        int trim = form.FormBorderStyle == FormBorderStyle.None ? 0 : 7;
        if (trim > 0 && bmp.Width > 40 && bmp.Height > 40)
        {
            using var cropped = bmp.Clone(new Rectangle(trim, 0, bmp.Width - trim * 2, bmp.Height - trim), bmp.PixelFormat);
            cropped.Save(filePath, ImageFormat.Png);
        }
        else
        {
            bmp.Save(filePath, ImageFormat.Png);
        }
        Console.WriteLine($"CAPTURED: {Path.GetFileName(filePath)}");
    }

    private static void CaptureApplicationScreens(IServiceProvider serviceProvider, string outDir)
    {
        Directory.CreateDirectory(outDir);

        // 1. AuthForm (Giriş & Kayıt)
        using (var authScope = serviceProvider.CreateScope())
        {
            ThemePalette.SetMode(AppThemeMode.Light);
            using var authForm = authScope.ServiceProvider.GetRequiredService<AuthForm>();
            authForm.Show();
            authForm.Activate();
            Task.Delay(400).GetAwaiter().GetResult();
            SaveFormScreenshot(authForm, Path.Combine(outDir, "01_giris_ekrani.png"));

            authForm.SetMode(true);
            Task.Delay(350).GetAwaiter().GetResult();
            SaveFormScreenshot(authForm, Path.Combine(outDir, "02_kayit_ekrani.png"));
            authForm.Close();
        }

        // 2. Oturum yükle ve MainForm modüllerini yakala
        using var mainScope = serviceProvider.CreateScope();
        var authService = mainScope.ServiceProvider.GetService<IAuthService>();
        var session = mainScope.ServiceProvider.GetRequiredService<IUserSession>();
        var saved = RememberMeStore.TryLoad();
        int uid = saved?.UserId ?? 1;
        if (authService is not null)
        {
            var profile = authService.GetProfileAsync(uid).GetAwaiter().GetResult();
            session.SetUser(profile.Id, profile.Email, profile.FullName);
        }

        ThemePalette.SetMode(AppThemeMode.Light);
        using var mainForm = mainScope.ServiceProvider.GetRequiredService<MainForm>();
        mainForm.Shown += async (_, _) =>
        {
            try
            {
                // MainForm'un kendi Shown -> RefreshAllModulesAsync akışının tamamlanmasını bekle
                await Task.Delay(3500);
                SaveFormScreenshot(mainForm, Path.Combine(outDir, "03_genel_bakis_acik.png"));

                ThemePalette.SetMode(AppThemeMode.Dark);
                await Task.Delay(600);
                SaveFormScreenshot(mainForm, Path.Combine(outDir, "04_genel_bakis_koyu.png"));

                ThemePalette.SetMode(AppThemeMode.Light);
                await Task.Delay(500);

                var pages = new (string Key, string File)[]
                {
                    ("courses", "05_dersler.png"),
                    ("schedule", "06_haftalik_program.png"),
                    ("attendance", "07_devamsizlik_takibi.png"),
                    ("exams-assignments", "08_sinavlar_ve_odevler.png"),
                    ("ai-import", "09_ai_asistan.png"),
                    ("profile", "10_profilim.png"),
                    ("settings", "11_ayarlar.png")
                };

                foreach (var (key, file) in pages)
                {
                    mainForm.NavigateTo(key);
                    await Task.Delay(550);
                    SaveFormScreenshot(mainForm, Path.Combine(outDir, file));
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CAPTURE ERROR: " + ex);
            }
            finally
            {
                Environment.Exit(0);
            }
        };
        Application.Run(mainForm);
    }
}
