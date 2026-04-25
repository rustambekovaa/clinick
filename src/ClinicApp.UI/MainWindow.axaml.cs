using System;
using System.Globalization;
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

    public MainWindow(IDashboardService dashboardService) : this()
    {
        _dashboardService = dashboardService;
        Opened += async (_, _) => await LoadDashboardAsync();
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
