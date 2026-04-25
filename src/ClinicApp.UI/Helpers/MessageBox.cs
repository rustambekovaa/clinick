using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ClinicApp.UI;

/// <summary>
/// Простой MessageBox для Avalonia (в базовой поставке его нет).
/// </summary>
public static class MessageBox
{
    public static Task Info(Window parent, string text) => Show(parent, "Информация", text, "#1E88E5");
    public static Task Warn(Window parent, string text) => Show(parent, "Внимание", text, "#FB8C00");
    public static Task Error(Window parent, string text) => Show(parent, "Ошибка", text, "#E53935");

    public static Task<bool> Confirm(Window parent, string text) => ShowConfirm(parent, "Подтверждение", text);

    private static Task Show(Window parent, string title, string text, string color)
    {
        var tcs = new TaskCompletionSource<bool>();
        var dialog = new Window
        {
            Title = title, Width = 420, Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        var ok = new Button { Content = "OK", Width = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        ok.Click += (_, _) => { tcs.TrySetResult(true); dialog.Close(); };
        dialog.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Children =
            {
                new TextBlock { Text = title, FontWeight = FontWeight.Bold, FontSize = 16, Foreground = SolidColorBrush.Parse(color) },
                new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) },
                ok
            }
        };
        _ = dialog.ShowDialog(parent).ContinueWith(_ => tcs.TrySetResult(true));
        return tcs.Task;
    }

    private static Task<bool> ShowConfirm(Window parent, string title, string text)
    {
        var tcs = new TaskCompletionSource<bool>();
        var dialog = new Window
        {
            Title = title, Width = 420, Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        var yes = new Button { Content = "Да", Width = 90 };
        var no  = new Button { Content = "Нет", Width = 90, Margin = new Thickness(8, 0, 0, 0) };
        yes.Click += (_, _) => { tcs.TrySetResult(true); dialog.Close(); };
        no.Click  += (_, _) => { tcs.TrySetResult(false); dialog.Close(); };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0),
            Children = { yes, no }
        };
        dialog.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Children =
            {
                new TextBlock { Text = title, FontWeight = FontWeight.Bold, FontSize = 16 },
                new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) },
                buttons
            }
        };
        _ = dialog.ShowDialog(parent);
        return tcs.Task;
    }
}
