using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.App.Services;
using TobaccoAssistant.App.ViewModels;

namespace TobaccoAssistant.App.Views;

public partial class MainWindow : Window
{
    public IRelayCommand FocusSearchCommand { get; }

    public MainWindow()
    {
        FocusSearchCommand = new RelayCommand(() => { SearchBox.Focus(); SearchBox.SelectAll(); });
        InitializeComponent();
        KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.K, KeyModifiers.Control), Command = FocusSearchCommand });
        KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.F, KeyModifiers.Control), Command = FocusSearchCommand });
        if (AppServices.Instance is { } app)
        {
            app.TopLevel = this;
            var s = app.Settings.Current;
            Width = Math.Max(MinWidth, s.WindowWidth);
            Height = Math.Max(MinHeight, s.WindowHeight);
            if (s.WindowX is { } x && s.WindowY is { } y)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Position = new PixelPoint(x, y);
            }
            if (s.WindowMaximized) WindowState = WindowState.Maximized;
        }
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainViewModel vm) vm.PropertyChanged += OnVmChanged;
            UpdateSidebar();
        };
        SizeChanged += (_, _) => UpdateSidebar();
        // Сканер штрихкодов работает как клавиатура: очень быстро «печатает» код и жмёт Enter.
        AddHandler(TextInputEvent, OnScanTextInput, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(KeyDownEvent, OnScanKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private readonly System.Text.StringBuilder _scanBuffer = new();
    private DateTime _scanFirst, _scanLast;
    /// <summary>Средний интервал между символами, при котором ввод считается сканером (человек печатает медленнее).</summary>
    private const double ScanMaxAvgMs = 45;
    private const double ScanGapResetMs = 120;

    private void OnScanTextInput(object? sender, TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text)) return;
        var now = DateTime.UtcNow;
        if (_scanBuffer.Length > 0 && (now - _scanLast).TotalMilliseconds > ScanGapResetMs) _scanBuffer.Clear();
        if (_scanBuffer.Length == 0) _scanFirst = now;
        _scanBuffer.Append(e.Text);
        _scanLast = now;
    }

    private void OnScanKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Return)) return;
        var code = _scanBuffer.ToString();
        var now = DateTime.UtcNow;
        bool fast = code.Length >= 6
                    && (now - _scanLast).TotalMilliseconds < ScanGapResetMs
                    && (_scanLast - _scanFirst).TotalMilliseconds / Math.Max(1, code.Length - 1) <= ScanMaxAvgMs;
        _scanBuffer.Clear();
        if (!fast || DataContext is not MainViewModel vm) return;
        // при включённом фоновом чтении код уже обработан хуком — здесь только убираем «напечатанное»
        bool hookHandles = GlobalHookActive;

        var focused = FocusManager?.GetFocusedElement();
        // в поле «Штрихкоды» редактора скан просто вписывается
        if (focused is TextBox { Tag: "barcode" }) return;
        // убираем «напечатанные» сканером символы из поля, где стоял курсор
        if (focused is TextBox tb && tb.Text is { } t && t.EndsWith(code, StringComparison.Ordinal))
            tb.Text = t[..^code.Length];
        e.Handled = true;
        if (!hookHandles) vm.HandleScan(code);
    }

    /// <summary>Включено ли фоновое чтение сканера (тогда скан обрабатывает хук).</summary>
    public bool GlobalHookActive { get; set; }

    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Show();
        Activate();
        Topmost = true;   // надёжно поднимает окно поверх кассы
        Topmost = false;
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SidebarCollapsed)) UpdateSidebar();
    }

    /// <summary>Адаптация под размер окна: на узком окне меню сворачивается до иконок.</summary>
    private void UpdateSidebar()
    {
        var collapsed = (DataContext as MainViewModel)?.SidebarCollapsed == true || Bounds.Width is > 0 and < 1080;
        Sidebar.Classes.Set("collapsed", collapsed);
    }

    private void OnViewerClick(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.IsViewerOpen = false;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && DataContext is MainViewModel { IsViewerOpen: true } vm) { vm.IsViewerOpen = false; e.Handled = true; return; }
        base.OnKeyDown(e);
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        switch (e.Key)
        {
            case Key.Down: vm.MoveSuggestion(1); e.Handled = true; break;
            case Key.Up: vm.MoveSuggestion(-1); e.Handled = true; break;
            case Key.Enter: vm.SubmitSearchCommand.Execute(null); e.Handled = true; break;
            case Key.Escape:
                if (vm.IsSuggestOpen) vm.IsSuggestOpen = false; else vm.ClearSearchCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }

    private void OnSearchFocus(object? sender, GotFocusEventArgs e)
    {
        if (DataContext is MainViewModel vm && !string.IsNullOrWhiteSpace(vm.SearchText) && vm.Suggestions.Count > 0)
            vm.IsSuggestOpen = true;
    }

    private void OnSuggestionTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm && SuggestList.SelectedItem is ProductItem item)
            vm.ChooseSuggestionCommand.Execute(item);
    }

    public void SaveWindowState()
    {
        if (AppServices.Instance is not { } app) return;
        var s = app.Settings.Current;
        s.WindowMaximized = WindowState == WindowState.Maximized;
        if (WindowState == WindowState.Normal)
        {
            s.WindowWidth = Width;
            s.WindowHeight = Height;
            s.WindowX = Position.X;
            s.WindowY = Position.Y;
        }
        app.Settings.Save();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        SaveWindowState();
        base.OnClosing(e);
    }
}
