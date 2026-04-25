using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ClinicApp.Business.Exceptions;
using ClinicApp.Business.Services;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Enums;
using ClinicApp.UI.Helpers;

namespace ClinicApp.UI.Views;

/// <summary>
/// Форма записи пациентов на приём.
/// Слева — список записей (можно фильтровать по дате), справа — форма создания.
/// Бизнес-логика (пересечение слотов, валидация) делегирована в AppointmentService.
/// </summary>
public partial class AppointmentsWindow : Window
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPatientService _patientService;
    private readonly IDoctorService _doctorService;
    private readonly IServiceService _serviceService;

    private readonly ObservableCollection<AppointmentRow> _rows = new();

    // кэш справочников — чтобы собирать человекочитаемые строки
    private List<Patient> _patients = new();
    private List<Doctor> _doctors = new();
    private List<MedicalService> _services = new();

    /// <summary>Если текущий пользователь — врач, видим только его записи.</summary>
    private int? _restrictToDoctorId;

    private AppointmentRow? _selected;

    public AppointmentsWindow() // для дизайнера
    {
        InitializeComponent();
        _appointmentService = null!;
        _patientService = null!;
        _doctorService = null!;
        _serviceService = null!;
    }

    public AppointmentsWindow(IAppointmentService appointmentService,
                              IPatientService patientService,
                              IDoctorService doctorService,
                              IServiceService serviceService)
    {
        InitializeComponent();
        _appointmentService = appointmentService;
        _patientService = patientService;
        _doctorService = doctorService;
        _serviceService = serviceService;

        AppointmentsGrid.ItemsSource = _rows;

        FilterDate.SelectedDate = DateTime.Today;
        AppointmentDate.SelectedDate = DateTime.Today.AddDays(1);

        Opened += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        try
        {
            _patients = (await _patientService.GetAllAsync()).OrderBy(p => p.LastName).ToList();
            _doctors = (await _doctorService.GetAllAsync()).OrderBy(d => d.LastName).ToList();
            _services = (await _serviceService.GetActiveAsync()).OrderBy(s => s.Name).ToList();

            // Ограничение для роли "Врач": работаем только со своими записями.
            if (UserSession.IsDoctor && UserSession.CurrentUser != null)
            {
                var me = await _doctorService.GetByUserIdAsync(UserSession.CurrentUser.Id);
                if (me != null)
                {
                    _restrictToDoctorId = me.Id;
                    // В выпадашке врача — только он сам (чтобы нельзя было записать к другому)
                    DoctorCombo.ItemsSource = new[] { me };
                    DoctorCombo.SelectedIndex = 0;
                    DoctorCombo.IsEnabled = false;
                }
            }
            else
            {
                DoctorCombo.ItemsSource = _doctors;
            }

            PatientCombo.ItemsSource = _patients;
            PatientCombo.DisplayMemberBinding = new Avalonia.Data.Binding(nameof(Patient.FullName));

            DoctorCombo.DisplayMemberBinding = new Avalonia.Data.Binding(nameof(Doctor.FullName));

            ServiceCombo.ItemsSource = _services;
            ServiceCombo.DisplayMemberBinding = new Avalonia.Data.Binding(nameof(MedicalService.Name));

            if (_patients.Count > 0) PatientCombo.SelectedIndex = 0;
            if (!UserSession.IsDoctor && _doctors.Count > 0) DoctorCombo.SelectedIndex = 0;
            if (_services.Count > 0) ServiceCombo.SelectedIndex = 0;

            // Врачи не могут создавать/отменять записи (это делает регистратор/админ).
            if (UserSession.IsDoctor)
            {
                BtnCreate.IsVisible = false;
                BtnCancelAppt.IsVisible = false;
            }

            await ReloadAppointmentsAsync();
        }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private async Task ReloadAppointmentsAsync(DateTime? filterDate = null)
    {
        var all = await _appointmentService.GetAllAsync();

        IEnumerable<Appointment> filtered = all;

        // Если вошёл врач — показываем только его записи
        if (_restrictToDoctorId.HasValue)
            filtered = filtered.Where(a => a.DoctorId == _restrictToDoctorId.Value);

        if (filterDate.HasValue)
        {
            var from = filterDate.Value.Date;
            var to = from.AddDays(1);
            filtered = filtered.Where(a => a.AppointmentDate >= from && a.AppointmentDate < to);
        }

        _rows.Clear();
        foreach (var a in filtered.OrderBy(x => x.AppointmentDate))
        {
            _rows.Add(new AppointmentRow
            {
                Id = a.Id,
                DateTime = a.AppointmentDate,
                PatientName = _patients.FirstOrDefault(p => p.Id == a.PatientId)?.FullName ?? "-",
                DoctorName = _doctors.FirstOrDefault(d => d.Id == a.DoctorId)?.FullName ?? "-",
                ServiceName = _services.FirstOrDefault(s => s.Id == a.MedicalServiceId)?.Name ?? "-",
                Status = a.Status,
                StatusText = StatusToString(a.Status)
            });
        }
    }

    private static string StatusToString(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Scheduled => "Запланирован",
        AppointmentStatus.Completed => "Проведён",
        AppointmentStatus.Cancelled => "Отменён",
        AppointmentStatus.NoShow    => "Не пришёл",
        _ => s.ToString()
    };

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        _selected = AppointmentsGrid.SelectedItem as AppointmentRow;

    private async void OnFilterClick(object? sender, RoutedEventArgs e)
    {
        var date = FilterDate.SelectedDate?.DateTime ?? DateTime.Today;
        await ReloadAppointmentsAsync(date);
    }

    private async void OnShowAllClick(object? sender, RoutedEventArgs e) =>
        await ReloadAppointmentsAsync();

    private async void OnCreateClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (PatientCombo.SelectedItem is not Patient p)
                throw new BusinessException("Выберите пациента.");
            if (DoctorCombo.SelectedItem is not Doctor d)
                throw new BusinessException("Выберите врача.");
            if (ServiceCombo.SelectedItem is not MedicalService s)
                throw new BusinessException("Выберите услугу.");

            var date = AppointmentDate.SelectedDate?.DateTime ?? DateTime.Today;
            var dateTime = date.Date
                .AddHours((int)(HourBox.Value ?? 10))
                .AddMinutes((int)(MinuteBox.Value ?? 0));

            var appointment = new Appointment
            {
                PatientId = p.Id,
                DoctorId = d.Id,
                MedicalServiceId = s.Id,
                AppointmentDate = dateTime,
                Notes = string.IsNullOrWhiteSpace(NotesBox.Text) ? null : NotesBox.Text!.Trim()
            };

            await _appointmentService.CreateAsync(appointment);
            await MessageBox.Info(this, $"Запись создана на {dateTime:dd.MM.yyyy HH:mm}.");

            NotesBox.Text = "";
            await ReloadAppointmentsAsync();
        }
        catch (BusinessException ex) { await MessageBox.Warn(this, ex.Message); }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private async void OnCancelAppointmentClick(object? sender, RoutedEventArgs e)
    {
        if (_selected is null) { await MessageBox.Warn(this, "Выберите запись."); return; }
        if (_selected.Status != AppointmentStatus.Scheduled)
        {
            await MessageBox.Warn(this, "Отменить можно только запланированную запись.");
            return;
        }
        if (!await MessageBox.Confirm(this,
            $"Отменить запись {_selected.PatientName} к {_selected.DoctorName} на {_selected.DateTime:dd.MM.yyyy HH:mm}?"))
            return;

        try
        {
            await _appointmentService.CancelAsync(_selected.Id);
            await ReloadAppointmentsAsync();
        }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    /// <summary>
    /// Упрощённое представление строки для DataGrid: плоские строковые поля
    /// вместо навигационных свойств, которые EF не всегда подгружает.
    /// </summary>
    private class AppointmentRow
    {
        public int Id { get; set; }
        public DateTime DateTime { get; set; }
        public string PatientName { get; set; } = "";
        public string DoctorName { get; set; } = "";
        public string ServiceName { get; set; } = "";
        public AppointmentStatus Status { get; set; }
        public string StatusText { get; set; } = "";
    }
}
