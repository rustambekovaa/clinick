using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ClinicApp.Business.Exceptions;
using ClinicApp.Business.Services;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Enums;
using ClinicApp.UI.Helpers;

namespace ClinicApp.UI.Views;

/// <summary>
/// Форма списка + редактирования пациентов.
/// Демонстрирует полный цикл CRUD: поиск, создание, редактирование, удаление.
/// </summary>
public partial class PatientEditWindow : Window
{
    private readonly IPatientService _patientService;
    private readonly IPdfReportService? _pdfReportService;
    private readonly ObservableCollection<Patient> _items = new();
    private Patient? _current;

    public PatientEditWindow() // для дизайнера
    {
        InitializeComponent();
        _patientService = null!;
    }

    public PatientEditWindow(IPatientService patientService, IPdfReportService pdfReportService)
    {
        InitializeComponent();
        _patientService = patientService;
        _pdfReportService = pdfReportService;
        PatientsGrid.ItemsSource = _items;
        GenderBox.SelectedIndex = 0;
        BirthDatePicker.SelectedDate = DateTime.Today.AddYears(-30);

        // Врач видит пациентов в режиме "только просмотр"
        if (!UserSession.CanManagePatients)
        {
            BtnNew.IsVisible = false;
            BtnSave.IsVisible = false;
            BtnDelete.IsVisible = false;
        }

        // Экспорт истории болезни — только врач и админ (регистратор не видит диагнозы)
        BtnExportPdf.IsVisible = UserSession.IsAdmin || UserSession.IsDoctor;

        Opened += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync(string? query = null)
    {
        try
        {
            var list = string.IsNullOrWhiteSpace(query)
                ? await _patientService.GetAllAsync()
                : await _patientService.SearchAsync(query);

            _items.Clear();
            foreach (var p in list.OrderBy(p => p.LastName)) _items.Add(p);
        }
        catch (Exception ex)
        {
            await MessageBox.Error(this, ex.Message);
        }
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (PatientsGrid.SelectedItem is not Patient p) { ClearForm(); return; }
        _current = p;

        LastNameBox.Text = p.LastName;
        FirstNameBox.Text = p.FirstName;
        MiddleNameBox.Text = p.MiddleName ?? "";
        BirthDatePicker.SelectedDate = p.BirthDate;
        GenderBox.SelectedIndex = p.Gender == Gender.Male ? 0 : 1;
        PhoneBox.Text = p.Phone;
        PolicyBox.Text = p.PolicyNumber;
    }

    private void OnNewClick(object? sender, RoutedEventArgs e)
    {
        _current = null;
        PatientsGrid.SelectedItem = null;
        ClearForm();
        LastNameBox.Focus();
    }

    private async void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var patient = _current ?? new Patient();
            patient.LastName = (LastNameBox.Text ?? "").Trim();
            patient.FirstName = (FirstNameBox.Text ?? "").Trim();
            patient.MiddleName = string.IsNullOrWhiteSpace(MiddleNameBox.Text) ? null : MiddleNameBox.Text!.Trim();
            patient.BirthDate = BirthDatePicker.SelectedDate?.DateTime ?? DateTime.Today;
            patient.Gender = GenderBox.SelectedIndex == 0 ? Gender.Male : Gender.Female;
            patient.Phone = (PhoneBox.Text ?? "").Trim();
            patient.PolicyNumber = (PolicyBox.Text ?? "").Trim();

            if (patient.Id == 0) await _patientService.CreateAsync(patient);
            else await _patientService.UpdateAsync(patient);

            await MessageBox.Info(this, "Пациент сохранён.");
            await LoadAsync();
        }
        catch (BusinessException ex) { await MessageBox.Warn(this, ex.Message); }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private async void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        if (_current is null) { await MessageBox.Warn(this, "Выберите пациента."); return; }
        if (!await MessageBox.Confirm(this, $"Удалить пациента «{_current.FullName}»?")) return;

        try
        {
            await _patientService.DeleteAsync(_current.Id);
            _current = null;
            ClearForm();
            await LoadAsync();
        }
        catch (BusinessException ex) { await MessageBox.Warn(this, ex.Message); }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private async void OnSearchClick(object? sender, RoutedEventArgs e) => await LoadAsync(SearchBox.Text);

    private async void OnSearchKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await LoadAsync(SearchBox.Text);
    }

    private async void OnRefreshClick(object? sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        await LoadAsync();
    }

    /// <summary>
    /// Экспорт истории болезни выбранного пациента в PDF-файл.
    /// Показывает системный диалог сохранения (StorageProvider в Avalonia 11),
    /// после генерации открывает PDF стандартным просмотрщиком ОС.
    /// </summary>
    private async void OnExportPdfClick(object? sender, RoutedEventArgs e)
    {
        if (_current is null) { await MessageBox.Warn(this, "Выберите пациента."); return; }
        if (_pdfReportService is null) return;

        try
        {
            // Имя файла по умолчанию — ФИО + дата
            var safeName = string.Concat(_current.FullName.Split(Path.GetInvalidFileNameChars()));
            var defaultName = $"История_{safeName}_{DateTime.Now:yyyy-MM-dd}.pdf";

            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Сохранить историю болезни",
                SuggestedFileName = defaultName,
                DefaultExtension = "pdf",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("PDF документ") { Patterns = new[] { "*.pdf" } }
                }
            });

            if (file is null) return; // пользователь отменил

            var path = file.Path.LocalPath;
            await _pdfReportService.GeneratePatientHistoryAsync(_current.Id, path);

            await MessageBox.Info(this, $"PDF сохранён:\n{path}");

            // Откроем файл средствами ОС
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch { /* если не удалось — ничего страшного, файл уже создан */ }
        }
        catch (BusinessException ex) { await MessageBox.Warn(this, ex.Message); }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private void ClearForm()
    {
        LastNameBox.Text = FirstNameBox.Text = MiddleNameBox.Text = PhoneBox.Text = PolicyBox.Text = "";
        BirthDatePicker.SelectedDate = DateTime.Today.AddYears(-30);
        GenderBox.SelectedIndex = 0;
    }
}
