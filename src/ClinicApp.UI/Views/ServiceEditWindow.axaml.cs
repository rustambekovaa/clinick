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

public partial class ServiceEditWindow : Window
{
    private readonly IServiceService _serviceService;
    private readonly ObservableCollection<MedicalService> _items = new();
    private MedicalService? _current;

    public ServiceEditWindow() // для дизайнера
    {
        InitializeComponent();
        _serviceService = null!;
    }

    public ServiceEditWindow(IServiceService serviceService)
    {
        InitializeComponent();
        _serviceService = serviceService;
        ServicesGrid.ItemsSource = _items;
        Opened += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var list = await _serviceService.GetAllAsync();
            _items.Clear();
            foreach (var s in list.OrderBy(s => s.Name)) _items.Add(s);
        }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ServicesGrid.SelectedItem is not MedicalService s) { ClearForm(); return; }
        _current = s;

        NameBox.Text = s.Name;
        DescriptionBox.Text = s.Description ?? "";
        PriceBox.Value = s.Price;
        DurationBox.Value = s.DurationMinutes;
        IsActiveBox.IsChecked = s.IsActive;
    }

    private void OnNewClick(object? sender, RoutedEventArgs e)
    {
        _current = null;
        ServicesGrid.SelectedItem = null;
        ClearForm();
        NameBox.Focus();
    }

    private async void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var s = _current ?? new MedicalService();
            s.Name = (NameBox.Text ?? "").Trim();
            s.Description = string.IsNullOrWhiteSpace(DescriptionBox.Text) ? null : DescriptionBox.Text!.Trim();
            s.Price = PriceBox.Value ?? 0;
            s.DurationMinutes = (int)(DurationBox.Value ?? 15);
            s.IsActive = IsActiveBox.IsChecked ?? true;

            if (s.Id == 0) await _serviceService.CreateAsync(s);
            else await _serviceService.UpdateAsync(s);

            await MessageBox.Info(this, "Услуга сохранена.");
            await LoadAsync();
        }
        catch (BusinessException ex) { await MessageBox.Warn(this, ex.Message); }
        catch (Exception ex) { await MessageBox.Error(this, ex.Message); }
    }

    private async void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        if (_current is null) { await MessageBox.Warn(this, "Выберите услугу."); return; }
        if (!await MessageBox.Confirm(this, $"Удалить услугу «{_current.Name}»?")) return;

        try
        {
            await _serviceService.DeleteAsync(_current.Id);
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
        NameBox.Text = DescriptionBox.Text = "";
        PriceBox.Value = 0;
        DurationBox.Value = 15;
        IsActiveBox.IsChecked = true;
    }
}
