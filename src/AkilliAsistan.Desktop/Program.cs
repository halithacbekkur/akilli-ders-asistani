using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Desktop.Forms;
using AkilliAsistan.Desktop.Infrastructure;
using AkilliAsistan.Desktop.Theme;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace AkilliAsistan.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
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
        var mainForm = serviceProvider.GetRequiredService<MainForm>();
        Application.Run(mainForm);
    }

    private static void HandleException(Exception ex)
    {
        string message = ex is DomainException
            ? ex.Message
            : "Beklenmeyen bir işlem hatası oluştu. Lütfen tekrar deneyin.";

        XtraMessageBox.Show(message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
