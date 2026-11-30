using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using TobaccoAssistant.App.Services;
using TobaccoAssistant.App.ViewModels;
using TobaccoAssistant.App.Views;

namespace TobaccoAssistant.App;

public partial class App : Application
{
    /// <summary>Папка данных для тестов/скриншотов; null — стандартная.</summary>
    public static string? DataDirOverride { get; set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                Log.Error("Ошибка в интерфейсе", e.Exception);
                e.Handled = true;
                if (desktop.MainWindow?.DataContext is MainViewModel vm)
                    vm.Toast("Произошла ошибка: " + e.Exception.Message, "error");
            };

            AppServices app;
            try
            {
                app = AppServices.Initialize(DataDirOverride);
            }
            catch (Exception ex)
            {
                Log.Error("Не удалось открыть базу данных", ex);
                desktop.MainWindow = new StartupErrorWindow(ex);
                base.OnFrameworkInitializationCompleted();
                return;
            }

            var vm = new MainViewModel(app);
            var window = new MainWindow { DataContext = vm };
            desktop.MainWindow = window;
            desktop.ShutdownRequested += (_, _) => window.SaveWindowState();
            StartScanner(app, vm, window, desktop);

            // ежедневная резервная копия — в фоне, не задерживая запуск
            if (app.Settings.Current.AutoBackup)
                _ = Task.Run(() =>
                {
                    try { app.Catalog.AutoBackupIfNeeded(); }
                    catch (Exception ex) { Log.Error("Автоматическая резервная копия не создана", ex); }
                });
        }
        base.OnFrameworkInitializationCompleted();
    }

    private GlobalScanHook? _hook;
    private ScanPopup? _popup;

    /// <summary>Фоновое чтение сканера: касса получает код как обычно, справочник показывает товар поверх.</summary>
    private void StartScanner(AppServices app, MainViewModel vm, MainWindow window, IClassicDesktopStyleApplicationLifetime desktop)
    {
        vm.ActivateRequested += window.BringToFront;
        vm.BackgroundScan += pvm =>
        {
            _popup ??= new ScanPopup();
            _popup.ShowFor(pvm, app.Settings.Current.ScanPopupSeconds);
        };
        if (!OperatingSystem.IsWindows() || !app.Settings.Current.GlobalScanner) return;
        _hook = new GlobalScanHook(code => Dispatcher.UIThread.Post(() =>
        {
            try { vm.OnGlobalScan(code, window.IsActive); }
            catch (Exception ex) { Log.Error("Ошибка обработки скана", ex); }
        }));
        window.GlobalHookActive = _hook.Start();
        desktop.Exit += (_, _) => _hook?.Dispose();
    }

    /// <summary>Включение/выключение из настроек без перезапуска.</summary>
    public void SetGlobalScanner(bool on)
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: MainWindow w } || w.DataContext is not MainViewModel vm) return;
        if (on && _hook is null && OperatingSystem.IsWindows())
        {
            _hook = new GlobalScanHook(code => Dispatcher.UIThread.Post(() => vm.OnGlobalScan(code, w.IsActive)));
            w.GlobalHookActive = _hook.Start();
        }
        else if (!on && _hook != null)
        {
            _hook.Dispose();
            _hook = null;
            w.GlobalHookActive = false;
        }
    }
}
