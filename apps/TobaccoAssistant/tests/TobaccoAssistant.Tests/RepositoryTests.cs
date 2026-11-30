using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Data;

namespace TobaccoAssistant.Tests;

public class RepositoryTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ta-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Fact]
    public void Seed_load_edit_delete_roundtrip()
    {
        var svc = TestHost.Create(_dir);
        svc.Initialize();
        var total = svc.Index.Products.Count;
        Assert.True(total > 100);

        // редактирование цены, количества, наличия
        var p = svc.Index.Get("vaporesso-xros-6")!.Clone();
        p.RetailPrice = 2490m; p.PurchasePrice = 1500.50m; p.Quantity = 7; p.InStock = true;
        svc.Save(p, svc.Index.GetCompatible(p, includeUnknown: true).Select(x => x.Link));
        var reloaded = svc.Index.Get("vaporesso-xros-6")!;
        Assert.Equal(2490m, reloaded.RetailPrice);
        Assert.Equal(1500.50m, reloaded.PurchasePrice);
        Assert.Equal(7, reloaded.Quantity);
        Assert.True(reloaded.InStock);
        Assert.Equal(8, svc.Index.GetCompatible(reloaded).Count);

        // новый товар со связью
        var np = new Product { Id = svc.NewId("Test", "Pod 9"), Name = "Test Pod 9", Brand = "Test", Category = ProductCategory.Cartridge, Platform = "XROS", ResistanceOhm = 0.9 };
        svc.Save(np, [new CompatibilityLink { DeviceId = "vaporesso-xros-6", ConsumableId = np.Id, Level = CompatibilityLevel.Confirmed, Note = "тест" }]);
        Assert.Equal(total + 1, svc.Index.Products.Count);
        Assert.Contains(svc.Index.GetCompatible(svc.Index.Get("vaporesso-xros-6")!), x => x.Product.Id == np.Id);
        Assert.Contains(svc.Index.Search.Search("test pod 9"), h => h.Product.Id == np.Id);

        // избранное
        svc.ToggleFavorite(svc.Index.Get(np.Id)!);
        Assert.True(svc.Index.Get(np.Id)!.IsFavorite);

        // удаление удаляет и связи
        svc.Delete(svc.Index.Get(np.Id)!);
        Assert.Null(svc.Index.Get(np.Id));
        Assert.DoesNotContain(svc.Index.Links, l => l.ConsumableId == np.Id);
    }

    [Fact]
    public void Export_import_and_backup_restore()
    {
        var svc = TestHost.Create(_dir);
        svc.Initialize();
        var p = svc.Index.Get("geekvape-b60")!.Clone();
        p.Quantity = 3; p.InStock = true;
        svc.Save(p, svc.Index.GetCompatible(p, true).Select(x => x.Link));

        var zip = Path.Combine(_dir, "export.zip");
        svc.Export(zip);
        Assert.True(File.Exists(zip));
        var json = Path.Combine(_dir, "export.json");
        svc.Export(json);
        var csv = Path.Combine(_dir, "stock.csv");
        svc.ExportCsv(csv);
        Assert.Contains("Geekvape B60", File.ReadAllText(csv));

        var backup = svc.CreateBackup();
        Assert.True(File.Exists(backup));

        // портим данные и восстанавливаем
        svc.Delete(svc.Index.Get("geekvape-b60")!);
        Assert.Null(svc.Index.Get("geekvape-b60"));
        svc.RestoreBackup(backup);
        Assert.Equal(3, svc.Index.Get("geekvape-b60")!.Quantity);

        // импорт с заменой
        svc.Delete(svc.Index.Get("geekvape-b60")!);
        var (count, links) = svc.Import(zip, replace: true);
        Assert.True(count > 100 && links > 200);
        Assert.Equal(3, svc.Index.Get("geekvape-b60")!.Quantity);
    }

    [Fact]
    public void Validation_rejects_bad_data()
    {
        var svc = TestHost.Create(_dir);
        svc.Initialize();
        var bad = new Product { Id = "x", Name = "", Brand = "B", Category = ProductCategory.Device };
        Assert.Throws<ArgumentException>(() => svc.Save(bad, []));
        bad.Name = "N"; bad.Quantity = -1;
        Assert.Throws<ArgumentException>(() => svc.Save(bad, []));
    }
}
