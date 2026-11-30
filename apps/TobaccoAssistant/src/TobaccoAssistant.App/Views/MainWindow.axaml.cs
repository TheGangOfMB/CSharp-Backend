using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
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
