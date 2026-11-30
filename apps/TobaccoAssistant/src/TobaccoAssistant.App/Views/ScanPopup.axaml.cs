using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using TobaccoAssistant.App.ViewModels;

namespace TobaccoAssistant.App.Views;

/// <summary>Окошко поверх кассы: что пробили, есть ли в наличии. Не забирает фокус у кассовой программы.</summary>
public partial class ScanPopup : Window
{
    private readonly DispatcherTimer _hide = new() { Interval = TimeSpan.FromSeconds(10) };

    public ScanPopup()
    {
        InitializeComponent();
        _hide.Tick += (_, _) => { _hide.Stop(); Hide(); };
    }

    public void ShowFor(ScanPopupViewModel vm, int seconds)
    {
        DataContext = vm;
        _hide.Interval = TimeSpan.FromSeconds(Math.Max(3, seconds));
        if (!IsVisible) Show();
        PlaceBottomRight();
        _hide.Stop();
        _hide.Start();
    }

    private void PlaceBottomRight()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null) return;
        var wa = screen.WorkingArea;
        var scale = screen.Scaling;
        var w = (int)(Bounds.Width * scale);
        var h = (int)(Bounds.Height * scale);
        Position = new PixelPoint(wa.Right - w - 8, wa.Bottom - h - 8);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        PlaceBottomRight();
    }

    private void OnClick(object? sender, PointerPressedEventArgs e)
    {
        _hide.Stop();
        Hide();
        (DataContext as ScanPopupViewModel)?.Open();
    }

    private void OnClose(object? sender, RoutedEventArgs e)
    {
        _hide.Stop();
        Hide();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // окно переиспользуется — не уничтожаем, только прячем (кроме выхода из программы)
        if (e.CloseReason != WindowCloseReason.ApplicationShutdown && e.CloseReason != WindowCloseReason.OwnerWindowClosing)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }
}
