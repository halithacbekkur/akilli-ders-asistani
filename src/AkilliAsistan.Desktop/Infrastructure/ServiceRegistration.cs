using System.Net.Http;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Desktop.Forms;
using AkilliAsistan.Desktop.Views;
using AkilliAsistan.Services.Implementations;
using AkilliAsistan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AkilliAsistan.Desktop.Infrastructure;

/// <summary>
/// Masaüstü uygulaması için Dependency Injection ve Neon PostgreSQL yapılandırması.
/// </summary>
public static class ServiceRegistration
{
    public static ServiceProvider BuildServiceProvider()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddUserSecrets<MainForm>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(45) });

        var rawConnection = configuration.GetConnectionString("DefaultConnection")
            ?? configuration["DATABASE_URL"];

        if (!string.IsNullOrWhiteSpace(rawConnection))
        {
            var normalized = ConnectionStringHelper.Normalize(rawConnection);
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(normalized));

            services.AddScoped<IAbsenceCalculator, AbsenceCalculator>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ICourseService, CourseService>();
            services.AddScoped<IScheduleService, ScheduleService>();
            services.AddScoped<IAttendanceService, AttendanceService>();
            services.AddScoped<IExamService, ExamService>();
            services.AddScoped<IAssignmentService, AssignmentService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IAcademicReportPdfService, AcademicReportPdfService>();
            services.AddScoped<INotificationCoordinator, NotificationCoordinator>();

            string? initialGeminiKey = configuration["Gemini:ApiKey"]
                ?? configuration["GEMINI_API_KEY"];
            string geminiModel = configuration["Gemini:Model"] ?? "gemini-flash-lite-latest";

            services.AddScoped<GeminiAiService>(sp => new GeminiAiService(
                sp.GetRequiredService<ICourseService>(),
                sp.GetRequiredService<IScheduleService>(),
                sp.GetRequiredService<IAttendanceService>(),
                sp.GetRequiredService<IExamService>(),
                sp.GetRequiredService<IAssignmentService>(),
                sp.GetRequiredService<HttpClient>(),
                initialGeminiKey,
                geminiModel));
            services.AddScoped<IAiScheduleParser>(sp => sp.GetRequiredService<GeminiAiService>());
            services.AddScoped<IAcademicAdvisorService>(sp => sp.GetRequiredService<GeminiAiService>());
        }

        services.AddSingleton<IUserSession, UserSession>();
        services.AddSingleton<DesktopNotificationChannel>();
        services.AddSingleton<INotificationChannel>(sp => sp.GetRequiredService<DesktopNotificationChannel>());
        services.AddTransient<AuthForm>();
        services.AddTransient<DashboardView>();
        services.AddTransient<CoursesView>();
        services.AddTransient<ScheduleView>();
        services.AddTransient<AttendanceView>();
        services.AddTransient<ExamsView>();
        services.AddTransient<AssignmentsView>();
        services.AddTransient<ExamsAndAssignmentsView>();
        services.AddTransient<AiAssistantView>();
        services.AddTransient<ProfileView>();
        services.AddTransient<SettingsView>();
        services.AddTransient<MainForm>();

        return services.BuildServiceProvider();
    }
}
