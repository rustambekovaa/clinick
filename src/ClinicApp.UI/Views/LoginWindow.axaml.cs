using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ClinicApp.Business.Exceptions;
using ClinicApp.Business.Services;
using ClinicApp.UI.Helpers;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicApp.UI.Views;

public partial class LoginWindow : Window
{
    private readonly IAuthService _auth;

    public LoginWindow() // нужен для дизайнера
    {
        InitializeComponent();
        _auth = null!;
    }

    public LoginWindow(IAuthService auth)
    {
        InitializeComponent();
        _auth = auth;
        LoginBox.Text = "admin";
    }

    private async void OnLoginClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var user = await _auth.LoginAsync(LoginBox.Text?.Trim() ?? "", PasswordBox.Text ?? "");
            UserSession.CurrentUser = user;

            var main = App.Services.GetRequiredService<MainWindow>();
            main.Show();
            Close();
        }
        catch (BusinessException ex)
        {
            await MessageBox.Warn(this, ex.Message);
        }
        catch (Exception ex)
        {
            await MessageBox.Error(this, "Непредвиденная ошибка: " + ex.Message);
        }
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close();
}
