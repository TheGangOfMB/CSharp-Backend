using System.Text.Json;
using System.Text.Json.Serialization;

namespace TobaccoAssistant.App.Services;

/// <summary>Пользовательские настройки, сохраняются в settings.json в папке данных.</summary>
public sealed class AppSettings
{
    public string Theme { get; set; } = "dark";           // dark | light | system
    public string CatalogViewMode { get; set; } = "grid"; // grid | table
    public bool SidebarCollapsed { get; set; }
    public bool AutoBackup { get; set; } = true;
    public bool ShowPurchasePrice { get; set; } = true;
    /// <summary>Слушать сканер, даже когда активна другая программа (касса).</summary>
    public bool GlobalScanner { get; set; } = true;
    public int ScanPopupSeconds { get; set; } = 10;
    /// <summary>COM-порт сканера (режим USB VCOM); пусто — не читать порт.</summary>
    public string ScannerPort { get; set; } = "";
    public int ScannerBaud { get; set; } = 9600;
    /// <summary>Какая версия поставляемой базы уже применена (для автообновления при новой версии программы).</summary>
    public string LastBundleVersion { get; set; } = "";
    public double WindowWidth { get; set; } = 1360;
    public double WindowHeight { get; set; } = 860;
    public int? WindowX { get; set; }
    public int? WindowY { get; set; }
    public bool WindowMaximized { get; set; }
    public List<string> RecentProductIds { get; set; } = [];
    public string LastCompatDeviceId { get; set; } = "";
    public string LastCompatConsumableId { get; set; } = "";
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;

public sealed class SettingsService
{
    private readonly string _path;
    public AppSettings Current { get; private set; } = new();

    public SettingsService(string path)
    {
        _path = path;
        Load();
    }

    public void Load()
    {
        try
        {
            if (File.Exists(_path))
                Current = JsonSerializer.Deserialize(File.ReadAllText(_path), SettingsJsonContext.Default.AppSettings) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            Log.Error("Не удалось прочитать настройки, используются значения по умолчанию", ex);
            Current = new AppSettings();
        }
    }

    public void Save()
    {
        try
        {
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Current, SettingsJsonContext.Default.AppSettings));
            File.Move(tmp, _path, overwrite: true);
        }
        catch (Exception ex)
        {
            Log.Error("Не удалось сохранить настройки", ex);
        }
    }

    public void PushRecent(string productId)
    {
        var list = Current.RecentProductIds;
        list.Remove(productId);
        list.Insert(0, productId);
        if (list.Count > 12) list.RemoveRange(12, list.Count - 12);
        Save();
    }
}
