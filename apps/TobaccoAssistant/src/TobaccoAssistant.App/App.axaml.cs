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
}
