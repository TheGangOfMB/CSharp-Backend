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
    private SerialScanReader? _serial;
    private ScanPopup? _popup;
    private MainViewModel? _vm;
    private MainWindow? _window;

    /// <summary>Режим «Проверка сканера»: всё, что приходит от сканера, пишется в ScannerTrace.</summary>
    public bool TraceEnabled { get; set; }
    /// <summary>Строка проверки сканера (вызывается в потоке интерфейса).</summary>
    public event Action<string>? ScannerTrace;
    public string SerialStatus { get; private set; } = "";

    /// <summary>Справочник запущен от имени администратора.</summary>
    public static bool IsElevated
    {
        get
        {
            if (!OperatingSystem.IsWindows()) return false;
            try
            {
                using var id = System.Security.Principal.WindowsIdentity.GetCurrent();
                return new System.Security.Principal.WindowsPrincipal(id).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }
    }

    private void Trace(string line)
    {
        if (TraceEnabled) Dispatcher.UIThread.Post(() => ScannerTrace?.Invoke(line));
    }

    /// <summary>Код от любого источника (хук клавиатуры или COM-порт).</summary>
    private void OnScanned(string code, string source) => Dispatcher.UIThread.Post(() =>
    {
        if (TraceEnabled) ScannerTrace?.Invoke($"✓ Распознан код ({source}): {code}");
        if (_vm is null || _window is null) return;
        try
        {
            // из COM-порта код не «печатается» в окно, поэтому и в активном окне обрабатываем здесь
            _vm.OnGlobalScan(code, _window.IsActive);
        }
        catch (Exception ex) { Log.Error("Ошибка обработки скана", ex); }
    });

    /// <summary>Фоновое чтение сканера: касса получает код как обычно, справочник показывает товар поверх.</summary>
    private void StartScanner(AppServices app, MainViewModel vm, MainWindow window, IClassicDesktopStyleApplicationLifetime desktop)
    {
        _vm = vm;
        _window = window;
        vm.ActivateRequested += window.BringToFront;
        vm.BackgroundScan += pvm =>
        {
            _popup ??= new ScanPopup();
            _popup.ShowFor(pvm, app.Settings.Current.ScanPopupSeconds);
        };
        desktop.Exit += (_, _) => { _hook?.Dispose(); _serial?.Dispose(); };
        if (!string.IsNullOrEmpty(app.Settings.Current.ScannerPort))
            OpenSerial(app.Settings.Current.ScannerPort, app.Settings.Current.ScannerBaud);
        if (OperatingSystem.IsWindows() && app.Settings.Current.GlobalScanner) SetGlobalScanner(true);
        Log.Info($"Сканер: фоновое чтение={(_hook?.IsActive == true)}, COM={app.Settings.Current.ScannerPort}, администратор={IsElevated}");
    }

    /// <summary>Включение/выключение из настроек без перезапуска.</summary>
    public void SetGlobalScanner(bool on)
    {
        if (_window is null) return;
        if (on && _hook is null && OperatingSystem.IsWindows())
        {
            _hook = new GlobalScanHook(code => OnScanned(code, "клавиатура"));
            _hook.KeyObserved = (key, time) => Trace($"клавиша {key}  ·  {time % 100000} мс");
            _window.GlobalHookActive = _hook.Start();
            if (!_window.GlobalHookActive) _hook = null;
        }
        else if (!on && _hook != null)
        {
            _hook.Dispose();
            _hook = null;
            _window.GlobalHookActive = false;
        }
    }

    public bool GlobalHookRunning => _hook?.IsActive == true;

    /// <summary>Читать сканер через COM-порт. Возвращает null при успехе или текст ошибки.</summary>
    public string? OpenSerial(string port, int baud)
    {
        _serial ??= new SerialScanReader(code => OnScanned(code, "COM-порт"))
        {
            RawObserved = data => Trace("COM ← " + Visible(data)),
        };
        var err = _serial.Open(SerialScanReader.StripHint(port), baud);
        SerialStatus = err ?? $"Подключено: {SerialScanReader.StripHint(port)}. Отсканируйте товар.";
        if (err != null) Log.Error("Сканер: " + err);
        return err;
    }

    public void CloseSerial()
    {
        _serial?.Close();
        SerialStatus = "";
    }

    /// <summary>Служебные символы сканера в читаемом виде (GS — разделитель «Честного знака»).</summary>
    private static string Visible(string s) => string.Concat(s.Select(c => c switch
    {
        '\r' => "⏎", '\n' => "↵", '\u001d' => "[GS]", < ' ' => $"[{(int)c:X2}]", _ => c.ToString(),
    }));
}
