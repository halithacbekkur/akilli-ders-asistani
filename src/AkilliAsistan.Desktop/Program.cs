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
}
