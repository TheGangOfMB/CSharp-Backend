using Microsoft.Data.Sqlite;
using TobaccoAssistant.Core;
using TobaccoAssistant.Data;

namespace TobaccoAssistant.Tests;

public class BarcodeAndStockTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ta-bc-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Theory]
    [InlineData("4006381333931", true)]
    [InlineData("4006381333932", false)]
    [InlineData("96385074", true)]
    [InlineData("036000291452", true)]
    public void Ean_checksum(string code, bool ok) => Assert.Equal(ok, Barcode.HasValidChecksum(code));

    [Fact]
    public void Assign_scan_and_upc_ean_equivalence()
    {
        var svc = TestHost.Create(_dir);
        svc.Initialize();
        var pod = svc.Index.Get("vaporesso-xros-corex3-08-3ml")!;
        svc.AssignBarcode(pod, " 036000291452 ");
        Assert.Equal(pod.Id, svc.Index.FindByBarcode("036000291452")?.Id);
        Assert.Equal(pod.Id, svc.Index.FindByBarcode("0036000291452")?.Id); // EAN-13 с ведущим нулём
        Assert.Null(svc.Index.FindByBarcode("4006381333931"));

        // перепривязка к другому товару убирает код у прежнего
        var other = svc.Index.Get("vaporesso-xros-corex3-12-2ml")!;
        svc.AssignBarcode(other, "036000291452");
        Assert.Equal(other.Id, svc.Index.FindByBarcode("036000291452")?.Id);
        Assert.Empty(svc.Index.Get(pod.Id)!.BarcodeList);
    }

    [Fact]
    public void Stock_csv_import_updates_only_shop_fields()
    {
        var svc = TestHost.Create(_dir);
        svc.Initialize();
        var csv = Path.Combine(_dir, "stock.csv");
        File.WriteAllText(csv, """
            Id;Название;В наличии;Количество;Закупочная цена;Розничная цена;Штрихкоды
            vaporesso-xros-6;;да;3;1950;2 890;4006381333931
            ;Geekvape B60 (Aegis Boost 2);;0;;;
            unknown-id;;да;5;;;
            """);
        var (n, notFound) = svc.ImportStockCsv(csv);
        Assert.Equal(2, n);
        Assert.Single(notFound);
        var x = svc.Index.Get("vaporesso-xros-6")!;
        Assert.True(x.InStock); Assert.Equal(3, x.Quantity); Assert.Equal(2890m, x.RetailPrice); Assert.Equal(1950m, x.PurchasePrice);
        Assert.Equal("Vaporesso XROS 6", x.Name); // характеристики не тронуты
        Assert.Equal(x.Id, svc.Index.FindByBarcode("4006381333931")?.Id);
        var b60 = svc.Index.Get("geekvape-b60")!;
        Assert.False(b60.InStock); Assert.Equal(0, b60.Quantity);

        // упрощённый формат и экспорт → импорт по кругу
        var out1 = Path.Combine(_dir, "out.csv");
        svc.ExportCsv(out1);
        Assert.Contains("4006381333931", File.ReadAllText(out1));
        var (n2, nf2) = svc.ImportStockCsv(out1);
        Assert.Equal(svc.Index.Products.Count, n2);
        Assert.Empty(nf2);
    }

    [Fact]
    public void Update_from_bundle_keeps_prices_stock_and_barcodes()
    {
        var svc = TestHost.Create(_dir);
        svc.Initialize();
        var p = svc.Index.Get("smoant-k-4-coil")!.Clone();
        p.InStock = true; p.Quantity = 9; p.RetailPrice = 1190m; p.IsFavorite = true;
        svc.Save(p, svc.Index.GetCompatible(p, true).Select(x => x.Link));
        svc.AssignBarcode(svc.Index.Get(p.Id)!, "96385074");
        svc.SeedFromBundle(replace: false);
        svc.Reload();
        var after = svc.Index.Get(p.Id)!;
        Assert.True(after.InStock); Assert.Equal(9, after.Quantity); Assert.Equal(1190m, after.RetailPrice); Assert.True(after.IsFavorite);
        Assert.Equal(p.Id, svc.Index.FindByBarcode("96385074")?.Id);
    }

    [Fact]
    public void Old_database_is_migrated()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "data"));
        var db = Path.Combine(_dir, "data", "catalog.db");
        using (var c = new SqliteConnection($"Data Source={db};Pooling=False"))
        {
            c.Open();
            using var cmd = c.CreateCommand();
            // схема версии 1 — без колонки barcodes
            cmd.CommandText = """
                CREATE TABLE meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);
                CREATE TABLE products (id TEXT PRIMARY KEY, name TEXT NOT NULL, brand TEXT NOT NULL, category INTEGER NOT NULL,
                  platform TEXT NOT NULL DEFAULT '', aliases TEXT NOT NULL DEFAULT '', resistance_ohm REAL NULL, resistance_min_ohm REAL NULL,
                  resistance_max_ohm REAL NULL, resistance_text TEXT NOT NULL DEFAULT '', power_min_w REAL NULL, power_max_w REAL NULL,
                  capacity_ml REAL NULL, capacity_text TEXT NOT NULL DEFAULT '', battery_mah INTEGER NULL, fill_type TEXT NOT NULL DEFAULT '',
                  coil_type TEXT NOT NULL DEFAULT '', pack_qty INTEGER NULL, summary TEXT NOT NULL DEFAULT '', features TEXT NOT NULL DEFAULT '',
                  limitations TEXT NOT NULL DEFAULT '', notes TEXT NOT NULL DEFAULT '', image_file TEXT NOT NULL DEFAULT '', image_source TEXT NOT NULL DEFAULT '',
                  source_urls TEXT NOT NULL DEFAULT '', verified_on TEXT NOT NULL DEFAULT '', source_kind TEXT NOT NULL DEFAULT 'official',
                  in_stock INTEGER NOT NULL DEFAULT 0, quantity INTEGER NOT NULL DEFAULT 0, purchase_price TEXT NULL, retail_price TEXT NULL,
                  is_favorite INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL, updated_at TEXT NOT NULL);
                INSERT INTO products(id,name,brand,category,in_stock,quantity,retail_price,created_at,updated_at)
                  VALUES ('my-item','Мой товар','Test',1,1,4,'500','2026-01-01T00:00:00Z','2026-01-01T00:00:00Z');
                """;
            cmd.ExecuteNonQuery();
        }
        var svc = TestHost.Create(_dir);
        svc.Initialize();
        var mine = svc.Index.Get("my-item")!;
        Assert.Equal(4, mine.Quantity);
        Assert.Equal(500m, mine.RetailPrice);
        svc.AssignBarcode(mine, "4006381333931");
        Assert.Equal("my-item", svc.Index.FindByBarcode("4006381333931")?.Id);
    }
}
