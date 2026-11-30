using CommunityToolkit.Mvvm.ComponentModel;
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

    public SettingsViewModel(MainViewModel main)
    {
        _main = main;
        var s = main.App.Settings.Current;
        _themeIndex = s.Theme switch { "light" => 1, "system" => 2, _ => 0 };
        _viewIndex = s.CatalogViewMode == "table" ? 1 : 0;
        _autoBackup = s.AutoBackup;
        _sidebarCollapsed = s.SidebarCollapsed;
        _globalScanner = s.GlobalScanner;
        Refresh();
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
