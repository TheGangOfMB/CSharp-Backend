using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using TobaccoAssistant.App.Services;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.App.ViewModels;

public sealed partial class SettingsViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    public override string Title => "Настройки";
    public override string NavKey => "settings";

    [ObservableProperty] private int _themeIndex;
    [ObservableProperty] private int _viewIndex;
    [ObservableProperty] private bool _autoBackup;
    [ObservableProperty] private bool _sidebarCollapsed;
    [ObservableProperty] private bool _globalScanner;
    public IReadOnlyList<string> ThemeOptions { get; } = ["Тёмная", "Светлая", "Как в Windows"];
    public IReadOnlyList<string> ViewOptions { get; } = ["Плитка", "Таблица"];
    public string DataDir => _main.App.Paths.DataDir;
    public string Version => typeof(SettingsViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
    public string Stats { get; private set; } = "";
    public string BackupsInfo { get; private set; } = "";
    public bool IsPortable => _main.App.Paths.IsPortable;
    public string LastScan => string.IsNullOrEmpty(_main.LastScan) ? "ещё не было" : _main.LastScan;

    // ── Проверка сканера ──
    private const string NoPort = "Не использовать";
    private static App? AppInstance => Avalonia.Application.Current as App;
    private DispatcherTimer? _traceTimer;
    private int _traceKeys, _traceScans, _traceCom;
    public ObservableCollection<string> TraceLines { get; } = [];
    [ObservableProperty] private bool _isTracing;
    [ObservableProperty] private string _traceSummary = "";
    [ObservableProperty] private string? _selectedPort;
    [ObservableProperty] private string _serialStatus = "";
    public ObservableCollection<string> Ports { get; } = [];
    public bool IsWindowsAdmin => App.IsElevated;
    public string AdminHint => !OperatingSystem.IsWindows() || App.IsElevated ? "" :
        "Справочник запущен без прав администратора. Если «Касса Розница» запущена от имени администратора, Windows не показывает справочнику нажатия сканера, пока активна касса. Тогда запустите справочник тоже от имени администратора.";
    public bool ShowAdminHint => AdminHint.Length > 0;
    private bool _suppressPort;

    public SettingsViewModel(MainViewModel main)
    {
        _main = main;
        var s = main.App.Settings.Current;
        _themeIndex = s.Theme switch { "light" => 1, "system" => 2, _ => 0 };
        _viewIndex = s.CatalogViewMode == "table" ? 1 : 0;
        _autoBackup = s.AutoBackup;
        _sidebarCollapsed = s.SidebarCollapsed;
        _globalScanner = s.GlobalScanner;
        RefreshPortList();
        _serialStatus = AppInstance?.SerialStatus ?? "";
        Refresh();
    }

    private void RefreshPortList()
    {
        _suppressPort = true;
        Ports.Clear();
        Ports.Add(NoPort);
        foreach (var p in SerialScanReader.ListPorts()) Ports.Add(p);
        var saved = _main.App.Settings.Current.ScannerPort;
        SelectedPort = string.IsNullOrEmpty(saved) ? NoPort
            : Ports.FirstOrDefault(p => SerialScanReader.StripHint(p).Equals(saved, StringComparison.OrdinalIgnoreCase)) ?? AddMissing(saved);
        _suppressPort = false;
    }

    private string AddMissing(string port) { Ports.Add(port); return port; }

    [RelayCommand]
    private void RefreshPorts()
    {
        RefreshPortList();
        _main.Toast(Ports.Count > 1 ? $"COM-порты: {string.Join(", ", Ports.Skip(1))}" : "COM-портов в системе нет — сканер не в режиме COM-порта");
    }

    partial void OnSelectedPortChanged(string? value)
    {
        if (_suppressPort || value is null) return;
        var settings = _main.App.Settings.Current;
        if (value == NoPort)
        {
            AppInstance?.CloseSerial();
            settings.ScannerPort = "";
            SerialStatus = "";
        }
        else
        {
            var err = AppInstance?.OpenSerial(value, settings.ScannerBaud);
            settings.ScannerPort = err is null ? SerialScanReader.StripHint(value) : settings.ScannerPort;
            SerialStatus = AppInstance?.SerialStatus ?? "";
            _main.Toast(err ?? $"Сканер читается через {SerialScanReader.StripHint(value)}", err is null ? "ok" : "error");
        }
        _main.App.Settings.Save();
    }

    [RelayCommand]
    private void ToggleTrace()
    {
        if (IsTracing) { StopTrace(); return; }
        var app = AppInstance;
        if (app is null) return;
        TraceLines.Clear();
        _traceKeys = _traceScans = _traceCom = 0;
        app.ScannerTrace += OnTrace;
        app.TraceEnabled = true;
        IsTracing = true;
        var hook = app.GlobalHookRunning ? "фоновое чтение клавиатуры включено" : "фоновое чтение клавиатуры ВЫКЛЮЧЕНО";
        var com = string.IsNullOrEmpty(_main.App.Settings.Current.ScannerPort) ? "COM-порт не выбран" : $"слушаю {_main.App.Settings.Current.ScannerPort}";
        TraceSummary = $"Идёт проверка (30 секунд): {hook}, {com}. Отсканируйте любой товар — можно прямо сейчас или переключившись в кассу.";
        _traceTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _traceTimer.Tick += (_, _) => StopTrace();
        _traceTimer.Start();
    }

    private void OnTrace(string line)
    {
        if (line.StartsWith("✓")) _traceScans++;
        else if (line.StartsWith("COM")) _traceCom++;
        else _traceKeys++;
        TraceLines.Insert(0, line);
        while (TraceLines.Count > 60) TraceLines.RemoveAt(TraceLines.Count - 1);
        OnPropertyChanged(nameof(LastScan));
    }

    private void StopTrace()
    {
        _traceTimer?.Stop();
        _traceTimer = null;
        if (AppInstance is { } app) { app.TraceEnabled = false; app.ScannerTrace -= OnTrace; }
        IsTracing = false;
        TraceSummary = (_traceScans, _traceKeys, _traceCom) switch
        {
            ( > 0, _, > 0) => "✓ Сканер работает через COM-порт, коды распознаются.",
            ( > 0, _, _) => "✓ Сканер работает как клавиатура, коды распознаются — и в справочнике, и при открытой кассе.",
            (0, _, > 0) => "Из COM-порта пришли данные, но код не собрался. Пришлите файл app.log из папки данных.",
            (0, > 0, _) => "Нажатия приходят, но не похожи на сканер (медленно или без Enter). Если вы печатали руками — это нормально, отсканируйте товар.",
            _ => OperatingSystem.IsWindows()
                ? "От сканера ничего не пришло. Значит, он работает не как клавиатура: скорее всего, в режиме COM-порта для кассы (или HID-POS). "
                  + (Ports.Count > 1 ? "Выберите COM-порт сканера ниже — если он не занят кассой, справочник будет читать его. " : "COM-портов в системе нет. ")
                  + "Надёжный вариант — перевести сканер в режим клавиатуры (USB HID): тогда код получают и касса, и справочник."
                  + (App.IsElevated ? "" : " Если касса запущена от администратора — запустите справочник тоже от администратора.")
                : "Проверка сканера работает только в Windows.",
        };
    }

    [RelayCommand]
    private void RestartAsAdmin()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (exe is null) return;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = true, Verb = "runas" });
            if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime d) d.Shutdown();
        }
        catch (Exception ex)
        {
            Log.Error("Перезапуск от администратора отменён", ex);
            _main.Toast("Перезапуск отменён");
        }
    }

    public override void OnCatalogChanged() => Refresh();

    private void Refresh()
    {
        var idx = _main.App.Catalog.Index;
        Stats = $"{idx.Products.Count} товаров · {idx.Links.Count} связей совместимости · {idx.Brands.Count} брендов";
        var backups = _main.App.Catalog.ListBackups();
        BackupsInfo = backups.Count == 0 ? "Резервных копий пока нет" : $"Копий: {backups.Count}, последняя — {backups[0].LastWriteTime.ToString("d MMMM yyyy, HH:mm", Fmt.Ru)}";
        OnPropertyChanged(nameof(Stats));
        OnPropertyChanged(nameof(BackupsInfo));
    }

    partial void OnThemeIndexChanged(int value)
    {
        var t = value switch { 1 => "light", 2 => "system", _ => "dark" };
        _main.ApplyTheme(t);
        _main.App.Settings.Current.Theme = t;
        _main.App.Settings.Save();
    }

    partial void OnViewIndexChanged(int value)
    {
        _main.App.Settings.Current.CatalogViewMode = value == 1 ? "table" : "grid";
        _main.App.Settings.Save();
    }

    partial void OnAutoBackupChanged(bool value)
    {
        _main.App.Settings.Current.AutoBackup = value;
        _main.App.Settings.Save();
    }

    partial void OnGlobalScannerChanged(bool value)
    {
        _main.App.Settings.Current.GlobalScanner = value;
        _main.App.Settings.Save();
        (Avalonia.Application.Current as App)?.SetGlobalScanner(value);
        _main.Toast(value ? "Сканер слушается и из кассы" : "Сканер работает только в окне справочника");
    }

    [RelayCommand]
    private void TestPopup()
    {
        var idx = _main.App.Catalog.Index;
        var sample = idx.Products.FirstOrDefault(p => p.BarcodeList.Any()) ?? idx.Products.First(p => p.InStock || p.IsDevice);
        var code = sample.BarcodeList.FirstOrDefault() ?? "0000000000000";
        _main.OnGlobalScan(code, activeWindow: false);
    }

    partial void OnSidebarCollapsedChanged(bool value)
    {
        if (_main.SidebarCollapsed != value) _main.ToggleSidebarCommand.Execute(null);
    }

    [RelayCommand] private Task OpenDataDir() => _main.App.OpenFolderAsync(DataDir);

    [RelayCommand]
    private void BackupNow()
    {
        _main.RunSafe(() =>
        {
            var p = _main.App.Catalog.CreateBackup();
            _main.Toast($"Резервная копия создана: {Path.GetFileName(p)}");
            Refresh();
        }, "Резервная копия не создана");
    }

    [RelayCommand]
    private async Task ResetCatalog()
    {
        if (!await _main.ConfirmAsync("Сбросить каталог?",
                "Каталог будет заменён исходной базой из поставки программы. Ваши товары, цены и наличие пропадут. Перед сбросом автоматически создаётся резервная копия.",
                "Сбросить", danger: true)) return;
        _main.RunSafe(() =>
        {
            _main.App.Catalog.CreateBackup(Path.Combine(_main.App.Paths.BackupsDir, $"before-reset-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.zip"));
            var n = _main.App.Catalog.SeedFromBundle(replace: true);
            _main.App.Catalog.Reload();
            _main.Toast($"Каталог восстановлен: {n} товаров");
        }, "Не удалось сбросить каталог");
    }

    [RelayCommand]
    private void UpdateFromBundle()
    {
        _main.RunSafe(() =>
        {
            var n = _main.App.Catalog.SeedFromBundle(replace: false);
            _main.App.Catalog.Reload();
            _main.Toast($"Исходная база применена: обновлено {n} товаров, ваши цены и наличие сохранены");
        }, "Не удалось обновить базу");
    }
}
