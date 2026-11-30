namespace TobaccoAssistant.Data;

/// <summary>
/// Пути к данным приложения. По умолчанию — %LOCALAPPDATA%\TobaccoAssistant.
/// Если рядом с .exe лежит файл «portable.txt», данные хранятся в папке «Data» рядом с программой (переносная версия).
/// </summary>
public sealed class AppPaths
{
    public string AppDir { get; }
    public string DataDir { get; }
    public string DbPath => Path.Combine(DataDir, "catalog.db");
    public string ImagesDir => Path.Combine(DataDir, "images");
    public string BackupsDir => Path.Combine(DataDir, "backups");
    public string SettingsPath => Path.Combine(DataDir, "settings.json");
    public string LogPath => Path.Combine(DataDir, "app.log");
    /// <summary>Исходная база, поставляемая с программой.</summary>
    public string SeedDir => Path.Combine(AppDir, "Seed");
    public string SeedCatalogPath => Path.Combine(SeedDir, "catalog.json");
    public string SeedImagesDir => Path.Combine(SeedDir, "images");
    public bool IsPortable { get; }

    public AppPaths(string? dataDirOverride = null)
    {
        AppDir = AppContext.BaseDirectory;
        if (dataDirOverride != null)
        {
            DataDir = dataDirOverride;
        }
        else if (File.Exists(Path.Combine(AppDir, "portable.txt")))
        {
            DataDir = Path.Combine(AppDir, "Data");
            IsPortable = true;
        }
        else
        {
            DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TobaccoAssistant");
        }
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(ImagesDir);
        Directory.CreateDirectory(BackupsDir);
    }
}
