using TobaccoAssistant.Core;
using TobaccoAssistant.Data;

namespace TobaccoAssistant.Tests;

/// <summary>Загружает реальную исходную базу (data/catalog.json) для тестов поиска и совместимости.</summary>
public sealed class SeedFixture
{
    public CatalogIndex Index { get; }
    public CatalogPackage Package { get; }

    public SeedFixture()
    {
        Package = CatalogJson.Load(Path.Combine(AppContext.BaseDirectory, "Seed", "catalog.json"));
        Index = new CatalogIndex(Package.Products, Package.Compatibility);
    }
}
