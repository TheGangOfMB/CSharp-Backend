using Avalonia.Controls;
using Avalonia.Platform.Storage;
using TobaccoAssistant.Data;

namespace TobaccoAssistant.App.Services;

/// <summary>Корень зависимостей приложения (небольшое приложение — без DI-контейнера).</summary>
public sealed class AppServices
{
    public static AppServices Instance { get; private set; } = null!;

    public AppPaths Paths { get; }
    public CatalogService Catalog { get; }
    public SettingsService Settings { get; }
    public TopLevel? TopLevel { get; set; }

    private AppServices(AppPaths paths)
    {
        Paths = paths;
        Log.Path = paths.LogPath;
        Settings = new SettingsService(paths.SettingsPath);
        Catalog = new CatalogService(paths);
    }

    public static AppServices Initialize(string? dataDir = null)
    {
        Instance = new AppServices(new AppPaths(dataDir));
        Instance.Catalog.Initialize();
        Instance.ApplyBundleUpdateIfNeeded();
        return Instance;
    }

    /// <summary>
    /// Новая версия программы принесла обновлённую базу — аккуратно вливаем её: новые товары добавляются,
    /// характеристики обновляются, а цены, остатки, штрихкоды и места, заданные в магазине, сохраняются.
    /// </summary>
    private void ApplyBundleUpdateIfNeeded()
    {
        try
        {
            var v = Catalog.BundleVersion;
            if (v.Length == 0 || v == Settings.Current.LastBundleVersion) return;
            if (Settings.Current.LastBundleVersion.Length > 0)
            {
                Catalog.CreateBackup(Path.Combine(Paths.BackupsDir, $"before-update-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.zip"));
                Catalog.SeedFromBundle(replace: false);
                Catalog.Reload();
                Log.Info("Применено обновление исходной базы " + v);
            }
            Settings.Current.LastBundleVersion = v;
            Settings.Save();
        }
        catch (Exception ex) { Log.Error("Не удалось применить обновление базы", ex); }
    }

    public async Task OpenUrlAsync(string url)
    {
        try
        {
            if (TopLevel?.Launcher is { } l && Uri.TryCreate(url, UriKind.Absolute, out var uri)) await l.LaunchUriAsync(uri);
        }
        catch (Exception ex) { Log.Error("Не удалось открыть ссылку " + url, ex); }
    }

    public async Task OpenFolderAsync(string path)
    {
        try
        {
            if (TopLevel?.Launcher is { } l) await l.LaunchDirectoryInfoAsync(new DirectoryInfo(path));
        }
        catch (Exception ex) { Log.Error("Не удалось открыть папку " + path, ex); }
    }

    public async Task<string?> PickOpenFileAsync(string title, params (string Name, string[] Patterns)[] filters)
    {
        if (TopLevel?.StorageProvider is not { } sp) return null;
        var files = await sp.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = filters.Select(f => new FilePickerFileType(f.Name) { Patterns = f.Patterns }).ToList(),
        });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    public async Task<string?> PickSaveFileAsync(string title, string suggestedName, string ext, string typeName)
    {
        if (TopLevel?.StorageProvider is not { } sp) return null;
        var file = await sp.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedName,
            DefaultExtension = ext,
            ShowOverwritePrompt = true,
            FileTypeChoices = [new FilePickerFileType(typeName) { Patterns = [$"*.{ext}"] }],
        });
        return file?.TryGetLocalPath();
    }
}
