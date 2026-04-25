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
/// История посещений (Visit).
/// Визит создаётся из запланированного приёма (Appointment) — при сохранении
/// приём автоматически переводится в статус Completed.
/// </summary>
public partial class VisitsWindow : Window
{
    private readonly IVisitService _visitService;
    private readonly IAppointmentService _appointmentService;
    private readonly IPatientService _patientService;
    private readonly IDoctorService _doctorService;

    private readonly ObservableCollection<VisitRow> _rows = new();

    private List<Patient> _patients = new();
    private List<Doctor> _doctors = new();
    private List<Appointment> _scheduledAppointments = new();

    private int? _restrictToDoctorId;

    private VisitRow? _selected;

    public VisitsWindow() // для дизайнера
    {
        InitializeComponent();
        _visitService = null!;
        _appointmentService = null!;
        _patientService = null!;
        _doctorService = null!;
    }

    public VisitsWindow(IVisitService visitService,
                        IAppointmentService appointmentService,
                        IPatientService patientService,
                        IDoctorService doctorService)
    {
        InitializeComponent();
        _visitService = visitService;
        _appointmentService = appointmentService;
        _patientService = patientService;
        _doctorService = doctorService;

        VisitsGrid.ItemsSource = _rows;

        Opened += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        try
        {
            _patients = (await _patientService.GetAllAsync()).OrderBy(p => p.LastName).ToList();
            _doctors = (await _doctorService.GetAllAsync()).OrderBy(d => d.LastName).ToList();

            // Ограничение по роли: врач видит только свои визиты
            if (UserSession.IsDoctor && UserSession.CurrentUser != null)
            {
                var me = await _doctorService.GetByUserIdAsync(UserSession.CurrentUser.Id);
                if (me != null) _restrictToDoctorId = me.Id;
            }

            // Фильтр по пациенту: "Все" + список
            var filterItems = new List<Patient>
            {
                new Patient { Id = 0, LastName = "Все пациенты", FirstName = "" }
            };
            filterItems.AddRange(_patients);

            PatientFilter.ItemsSource = filterItems;
            PatientFilter.DisplayMemberBinding = new Avalonia.Data.Binding(nameof(Patient.FullName));
            PatientFilter.SelectedIndex = 0;

            await ReloadAppointmentsCombo();
            await ReloadVisitsAsync();
        }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private async Task ReloadAppointmentsCombo()
    {
        var all = await _appointmentService.GetAllAsync();
        _scheduledAppointments = all
            .Where(a => a.Status == AppointmentStatus.Scheduled)
            .Where(a => !_restrictToDoctorId.HasValue || a.DoctorId == _restrictToDoctorId.Value)
            .OrderBy(a => a.AppointmentDate)
            .ToList();

        var display = _scheduledAppointments.Select(a =>
        {
            var patient = _patients.FirstOrDefault(p => p.Id == a.PatientId)?.FullName ?? "?";
            var doctor = _doctors.FirstOrDefault(d => d.Id == a.DoctorId)?.FullName ?? "?";
            return new AppointmentItem
            {
                Id = a.Id,
                Display = $"{a.AppointmentDate:dd.MM.yyyy HH:mm} — {patient} → {doctor}"
            };
        }).ToList();

        AppointmentCombo.ItemsSource = display;
        AppointmentCombo.DisplayMemberBinding = new Avalonia.Data.Binding(nameof(AppointmentItem.Display));
        if (display.Count > 0) AppointmentCombo.SelectedIndex = 0;
    }

    private async Task ReloadVisitsAsync(int? patientId = null)
    {
        IEnumerable<Visit> all;
        if (_restrictToDoctorId.HasValue)
        {
            // Врач видит только свои визиты (возможно ещё отфильтрованные по пациенту)
            all = await _visitService.GetByDoctorAsync(_restrictToDoctorId.Value);
            if (patientId.HasValue && patientId.Value > 0)
                all = all.Where(v => v.PatientId == patientId.Value);
        }
        else
        {
            all = patientId.HasValue && patientId.Value > 0
                ? await _visitService.GetByPatientAsync(patientId.Value)
                : await _visitService.GetAllAsync();
        }

        _rows.Clear();
        foreach (var v in all.OrderByDescending(v => v.VisitDate))
        {
            _rows.Add(new VisitRow
            {
                Id = v.Id,
                VisitDate = v.VisitDate,
                PatientName = _patients.FirstOrDefault(p => p.Id == v.PatientId)?.FullName ?? "-",
                DoctorName  = _doctors.FirstOrDefault(d => d.Id == v.DoctorId)?.FullName  ?? "-",
                Diagnosis   = v.Diagnosis,
                Complaints  = v.Complaints,
                Prescription = v.Prescription ?? "",
                Recommendations = v.Recommendations ?? ""
            });
        }

        ClearDetails();
    }

    private void OnVisitSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        _selected = VisitsGrid.SelectedItem as VisitRow;
        if (_selected == null) { ClearDetails(); return; }
        DetailComplaints.Text = _selected.Complaints;
        DetailPrescription.Text = string.IsNullOrWhiteSpace(_selected.Prescription) ? "—" : _selected.Prescription;
        DetailRecommendations.Text = string.IsNullOrWhiteSpace(_selected.Recommendations) ? "—" : _selected.Recommendations;
    }

    private void ClearDetails()
    {
        DetailComplaints.Text = DetailPrescription.Text = DetailRecommendations.Text = "";
    }

    private async void OnFilterClick(object? sender, RoutedEventArgs e)
    {
        var patient = PatientFilter.SelectedItem as Patient;
        await ReloadVisitsAsync(patient?.Id ?? 0);
    }

    private async void OnShowAllClick(object? sender, RoutedEventArgs e)
    {
        PatientFilter.SelectedIndex = 0;
        await ReloadVisitsAsync();
    }

    private async void OnSaveVisitClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (AppointmentCombo.SelectedItem is not AppointmentItem item)
                throw new BusinessException("Выберите запланированный приём.");

            await _visitService.CreateFromAppointmentAsync(
                item.Id,
                ComplaintsBox.Text ?? "",
                DiagnosisBox.Text ?? "",
                PrescriptionBox.Text,
                RecommendationsBox.Text);

            await MessageBox.Info(this, "Визит оформлен, запись переведена в статус «Проведён».");

            ComplaintsBox.Text = DiagnosisBox.Text = PrescriptionBox.Text = RecommendationsBox.Text = "";

            await ReloadAppointmentsCombo();
            await ReloadVisitsAsync();
        }
        catch (BusinessException ex) { await MessageBox.Warn(this, ex.Message); }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private class VisitRow
    {
        public int Id { get; set; }
        public DateTime VisitDate { get; set; }
        public string PatientName { get; set; } = "";
        public string DoctorName { get; set; } = "";
        public string Diagnosis { get; set; } = "";
        public string Complaints { get; set; } = "";
        public string Prescription { get; set; } = "";
        public string Recommendations { get; set; } = "";
    }

    private class AppointmentItem
    {
        public int Id { get; set; }
        public string Display { get; set; } = "";
    }
}
