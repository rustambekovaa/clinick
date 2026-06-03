using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ClinicApp.Business.Services;
using ClinicApp.UI.Helpers;
using ClinicApp.UI.Views;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicApp.UI;

public partial class MainWindow : Window
{
    private readonly IDashboardService? _dashboardService;
    private readonly IAppointmentService? _appointmentService;
    private readonly IDoctorService? _doctorService;
    private readonly IPatientService? _patientService;

    /// <summary>Окно времени для напоминаний о ближайших приёмах.</summary>
    private static readonly TimeSpan ReminderWindow = TimeSpan.FromHours(2);

    public MainWindow()
    {
        InitializeComponent();

        var user = UserSession.CurrentUser;
        UserText.Text = user is null ? "" : $"{user.FullName} ({RoleText(user.Role)})";
        WelcomeText.Text = user is null
            ? ""
            : $"Вы вошли как {user.FullName}. Роль: {RoleText(user.Role)}.";

        ApplyRoleVisibility();
    }

    public MainWindow(IDashboardService dashboardService,
                      IAppointmentService appointmentService,
                      IDoctorService doctorService,
                      IPatientService patientService) : this()
    {
        _dashboardService   = dashboardService;
        _appointmentService = appointmentService;
        _doctorService      = doctorService;
        _patientService     = patientService;

        Opened += async (_, _) =>
        {
            await LoadDashboardAsync();
            await ShowDoctorRemindersAsync();
        };
    }

    /// <summary>
    /// Подтягивает агрегированные показатели и выводит их в карточки/таблицы.
    /// </summary>
    private async System.Threading.Tasks.Task LoadDashboardAsync()
    {
        if (_dashboardService is null) return;
        try
        {
            StatusText.Text = "Загрузка сводки…";
            var s = await _dashboardService.GetStatsAsync();

            KpiPatients.Text = s.TotalPatients.ToString();
            KpiToday.Text    = s.AppointmentsToday.ToString();
            KpiWeek.Text     = s.AppointmentsThisWeek.ToString();
            KpiVisits.Text   = s.VisitsThisMonth.ToString();
            KpiRevenue.Text  = s.RevenueThisMonth.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) + " сом";

            TopDoctorsGrid.ItemsSource = s.TopDoctors;
            TopDoctorsEmpty.IsVisible  = s.TopDoctors.Count == 0;

            TodayGrid.ItemsSource = s.TodayList;
            TodayEmpty.IsVisible  = s.TodayList.Count == 0;

            StatusText.Text = "Готов";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка загрузки сводки: " + ex.Message;
        }
    }

    /// <summary>
    /// Скрывает разделы/кнопки, недоступные для текущей роли.
    /// </summary>
    private void ApplyRoleVisibility()
    {
        // Справочники: врачи и услуги — только админ.
        BtnDoctors.IsVisible   = UserSession.CanManageCatalogs;
        MenuDoctors.IsVisible  = UserSession.CanManageCatalogs;

        // Услуги — просмотр регистратору и админу; врачу не нужны в повседневной работе.
        var canSeeServices = UserSession.IsAdmin || UserSession.IsRegistrar;
        BtnServices.IsVisible  = canSeeServices;
        MenuServices.IsVisible = canSeeServices;

        // Пациенты — всем ролям доступны (врачу — только для просмотра).
        BtnPatients.IsVisible  = true;
        MenuPatients.IsVisible = true;

        // Запись на приём — регистратор и админ
        BtnAppointments.IsVisible  = UserSession.CanBookAppointments || UserSession.IsDoctor;
        MenuAppointments.IsVisible = BtnAppointments.IsVisible;

        // Посещения — врач и админ
        BtnVisits.IsVisible  = UserSession.CanManageVisits;
        MenuVisits.IsVisible = UserSession.CanManageVisits;
    }

    /// <summary>
    /// Если вошёл врач — показываем напоминание о его ближайших приёмах
    /// (на ближайшие два часа). Регистратор и администратор уведомлений не получают.
    /// </summary>
    private async System.Threading.Tasks.Task ShowDoctorRemindersAsync()
    {
        if (!UserSession.IsDoctor) return;
        if (_appointmentService is null || _doctorService is null || _patientService is null) return;
        if (UserSession.CurrentUser is null) return;

        try
        {
            var doctor = await _doctorService.GetByUserIdAsync(UserSession.CurrentUser.Id);
            if (doctor is null) return;

            var upcoming = (await _appointmentService.GetUpcomingForDoctorAsync(doctor.Id, ReminderWindow)).ToList();
            if (upcoming.Count == 0) return;

            // Подтягиваем имена пациентов одним запросом, без N+1
            var patients = (await _patientService.GetAllAsync()).ToDictionary(p => p.Id);

            var sb = new StringBuilder();
            sb.AppendLine($"У вас {DeclineAppointments(upcoming.Count)} в ближайшие 2 часа:");
            sb.AppendLine();
            foreach (var a in upcoming)
            {
                var name = patients.TryGetValue(a.PatientId, out var p)
                    ? p.FullName
                    : $"пациент #{a.PatientId}";
                sb.AppendLine($"• {a.AppointmentDate:HH:mm} — {name}");
            }

            await MessageBox.Info(this, sb.ToString().TrimEnd());
        }
        catch
        {
            // Сбой напоминаний не должен мешать работе — молчаливо игнорируем.
        }
    }

    private static string DeclineAppointments(int n)
    {
        int last2 = n % 100;
        int last1 = n % 10;
        string word;
        if (last2 >= 11 && last2 <= 14) word = "запланированных приёмов";
        else if (last1 == 1)            word = "запланированный приём";
        else if (last1 >= 2 && last1 <= 4) word = "запланированных приёма";
        else                            word = "запланированных приёмов";
        return $"{n} {word}";
    }

    private static string RoleText(Domain.Enums.UserRole role) => role switch
    {
        Domain.Enums.UserRole.Administrator => "Администратор",
        Domain.Enums.UserRole.Doctor        => "Врач",
        Domain.Enums.UserRole.Registrar     => "Регистратор",
        _ => role.ToString()
    };

    private void OnExitClick(object? sender, RoutedEventArgs e) => Close();

    private async void OnPatientsClick(object? sender, RoutedEventArgs e)
    {
        var win = App.Services.GetRequiredService<PatientEditWindow>();
        await win.ShowDialog(this);
    }

    private async void OnDoctorsClick(object? sender, RoutedEventArgs e)
    {
        var win = App.Services.GetRequiredService<DoctorEditWindow>();
        await win.ShowDialog(this);
    }

    private async void OnServicesClick(object? sender, RoutedEventArgs e)
    {
        var win = App.Services.GetRequiredService<ServiceEditWindow>();
        await win.ShowDialog(this);
    }

    private async void OnAppointmentsClick(object? sender, RoutedEventArgs e)
    {
        var win = App.Services.GetRequiredService<AppointmentsWindow>();
        await win.ShowDialog(this);
    }

    private async void OnVisitsClick(object? sender, RoutedEventArgs e)
    {
        var win = App.Services.GetRequiredService<VisitsWindow>();
        await win.ShowDialog(this);
    }
}
