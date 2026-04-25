using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ClinicApp.Business.Exceptions;
using ClinicApp.Business.Services;
using ClinicApp.Domain.Entities;

namespace ClinicApp.UI.Views;

/// <summary>
/// Форма списка + редактирования врачей. При создании нового врача
/// одновременно создаётся учётная запись (User) с ролью Doctor.
/// </summary>
public partial class DoctorEditWindow : Window
{
    private readonly IDoctorService _doctorService;
    private readonly ObservableCollection<Doctor> _items = new();
    private Doctor? _current;

    public DoctorEditWindow() // для дизайнера
    {
        InitializeComponent();
        _doctorService = null!;
    }

    public DoctorEditWindow(IDoctorService doctorService)
    {
        InitializeComponent();
        _doctorService = doctorService;
        DoctorsGrid.ItemsSource = _items;
        Opened += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var list = await _doctorService.GetAllAsync();
            _items.Clear();
            foreach (var d in list.OrderBy(d => d.LastName)) _items.Add(d);
        }
        catch (Exception ex)
        {
            await MessageBox.Error(this, ex.Message);
        }
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DoctorsGrid.SelectedItem is not Doctor d) { ClearForm(); return; }
        _current = d;

        LastNameBox.Text = d.LastName;
        FirstNameBox.Text = d.FirstName;
        MiddleNameBox.Text = d.MiddleName ?? "";
        SpecializationBox.Text = d.Specialization;
        PhoneBox.Text = d.Phone ?? "";
        CabinetBox.Text = d.Cabinet ?? "";
        ExperienceBox.Value = d.ExperienceYears;

        // Логин/пароль не показываем и не редактируем существующим
        LoginBox.Text = "";
        PasswordBox.Text = "";
        LoginBox.IsEnabled = false;
        PasswordBox.IsEnabled = false;
    }

    private void OnNewClick(object? sender, RoutedEventArgs e)
    {
        _current = null;
        DoctorsGrid.SelectedItem = null;
        ClearForm();
        LoginBox.IsEnabled = true;
        PasswordBox.IsEnabled = true;
        LastNameBox.Focus();
    }

    private async void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_current == null)
            {
                // Создание — нужны логин/пароль
                var doctor = new Doctor
                {
                    LastName = (LastNameBox.Text ?? "").Trim(),
                    FirstName = (FirstNameBox.Text ?? "").Trim(),
                    MiddleName = string.IsNullOrWhiteSpace(MiddleNameBox.Text) ? null : MiddleNameBox.Text!.Trim(),
                    Specialization = (SpecializationBox.Text ?? "").Trim(),
                    Phone = string.IsNullOrWhiteSpace(PhoneBox.Text) ? null : PhoneBox.Text!.Trim(),
                    Cabinet = string.IsNullOrWhiteSpace(CabinetBox.Text) ? null : CabinetBox.Text!.Trim(),
                    ExperienceYears = (int)(ExperienceBox.Value ?? 0)
                };

                var login = (LoginBox.Text ?? "").Trim();
                var password = PasswordBox.Text ?? "";
                if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                    throw new BusinessException("Для нового врача укажите логин и пароль.");
                if (password.Length < 4)
                    throw new BusinessException("Пароль должен быть не короче 4 символов.");

                await _doctorService.CreateAsync(doctor, login, password);
            }
            else
            {
                // Обновление существующего
                _current.LastName = (LastNameBox.Text ?? "").Trim();
                _current.FirstName = (FirstNameBox.Text ?? "").Trim();
                _current.MiddleName = string.IsNullOrWhiteSpace(MiddleNameBox.Text) ? null : MiddleNameBox.Text!.Trim();
                _current.Specialization = (SpecializationBox.Text ?? "").Trim();
                _current.Phone = string.IsNullOrWhiteSpace(PhoneBox.Text) ? null : PhoneBox.Text!.Trim();
                _current.Cabinet = string.IsNullOrWhiteSpace(CabinetBox.Text) ? null : CabinetBox.Text!.Trim();
                _current.ExperienceYears = (int)(ExperienceBox.Value ?? 0);

                await _doctorService.UpdateAsync(_current);
            }

            await MessageBox.Info(this, "Данные врача сохранены.");
            await LoadAsync();
        }
        catch (BusinessException ex) { await MessageBox.Warn(this, ex.Message); }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private async void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        if (_current is null) { await MessageBox.Warn(this, "Выберите врача."); return; }
        if (!await MessageBox.Confirm(this, $"Удалить врача «{_current.FullName}»?")) return;

        try
        {
            await _doctorService.DeleteAsync(_current.Id);
            _current = null;
            ClearForm();
            await LoadAsync();
        }
        catch (BusinessException ex) { await MessageBox.Warn(this, ex.Message); }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private void ClearForm()
    {
        LastNameBox.Text = FirstNameBox.Text = MiddleNameBox.Text = SpecializationBox.Text =
            PhoneBox.Text = CabinetBox.Text = LoginBox.Text = PasswordBox.Text = "";
        ExperienceBox.Value = 0;
        LoginBox.IsEnabled = true;
        PasswordBox.IsEnabled = true;
    }
}
