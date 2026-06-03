using System;
using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ClinicApp.Business.Services;
using ClinicApp.Data;
using ClinicApp.Domain.Interfaces;
using ClinicApp.UI.Helpers;
using ClinicApp.UI.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;

namespace ClinicApp.UI;

/// <summary>
/// Настраивает DI-контейнер, применяет миграции, открывает окно входа.
/// </summary>
public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // QuestPDF: бесплатная community-лицензия для учебного/некоммерческого проекта.
        QuestPDF.Settings.License = LicenseType.Community;

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        var services = new ServiceCollection();

        services.AddDbContext<ClinicDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Контекст текущего пользователя (читает из статического UserSession в UI)
        services.AddScoped<ICurrentUserContext, CurrentUserContext>();

        // Сервис аудита — должен регистрироваться до тех, кто его использует
        services.AddScoped<IAuditLogService, AuditLogService>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IServiceService, ServiceService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IVisitService, VisitService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IPdfReportService, PdfReportService>();

        services.AddTransient<LoginWindow>();
        services.AddTransient<MainWindow>();
        services.AddTransient<PatientEditWindow>();
        services.AddTransient<DoctorEditWindow>();
        services.AddTransient<ServiceEditWindow>();
        services.AddTransient<AppointmentsWindow>();
        services.AddTransient<VisitsWindow>();

        Services = services.BuildServiceProvider();

        // Применяем миграции при старте
        try
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            db.Database.Migrate();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(
                "Не удалось подключиться к базе данных. " +
                "Убедитесь, что SQL Server запущен (docker ps) и строка подключения " +
                "в appsettings.json корректна.\n" + ex);
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var login = Services.GetRequiredService<LoginWindow>();
            desktop.MainWindow = login;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
