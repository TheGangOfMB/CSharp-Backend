using System.Text.Json;
using System.Text.Json.Serialization;
using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Data;

/// <summary>Формат файла импорта/экспорта каталога (catalog.json).</summary>
public sealed class CatalogPackage
{
    public int FormatVersion { get; set; } = 1;
    public string App { get; set; } = "Tobacco Assistant";
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
    public string Note { get; set; } = "";
    public List<Product> Products { get; set; } = [];
    public List<CompatibilityLink> Compatibility { get; set; } = [];
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true, DefaultIgnoreCondition = JsonIgnoreCondition.Never)]
[JsonSerializable(typeof(CatalogPackage))]
internal sealed partial class CatalogJsonContext : JsonSerializerContext;

public static class CatalogJson
{
    private static readonly JsonSerializerOptions ReadOptions = new(CatalogJsonContext.Default.Options)
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly CatalogJsonContext ReadContext = new(ReadOptions);

    public static string Serialize(CatalogPackage p) => JsonSerializer.Serialize(p, CatalogJsonContext.Default.CatalogPackage);

    public static CatalogPackage Deserialize(string json)
        => JsonSerializer.Deserialize(json, ReadContext.CatalogPackage) ?? throw new InvalidDataException("Пустой файл каталога.");

    public static CatalogPackage Load(string path) => Deserialize(File.ReadAllText(path));
}
