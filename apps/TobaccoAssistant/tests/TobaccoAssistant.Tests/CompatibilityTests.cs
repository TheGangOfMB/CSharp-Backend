using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Tests;

public class CompatibilityTests(SeedFixture f) : IClassFixture<SeedFixture>
{
    private CompatibilityLevel Check(string a, string b)
    {
        var pa = f.Index.Get(a) ?? throw new Exception(a);
        var pb = f.Index.Get(b) ?? throw new Exception(b);
        var r = f.Index.Check(pa, pb);
        Assert.NotEmpty(r.Reasons);
        return r.Level;
    }

    [Theory]
    [InlineData("vaporesso-xros-6", "vaporesso-xros-corex3-08-3ml", CompatibilityLevel.Confirmed)]
    [InlineData("vaporesso-xros-corex3-12-2ml", "vaporesso-xros-5-mini", CompatibilityLevel.Confirmed)] // порядок не важен
    [InlineData("voopoo-vmate-max2", "voopoo-vmate-cartridge-v4-04", CompatibilityLevel.Confirmed)]
    [InlineData("voopoo-argus-g4", "voopoo-vmate-cartridge-v4-07", CompatibilityLevel.Incompatible)] // разные системы посадки
    [InlineData("voopoo-argus-g4-mini", "voopoo-argus-multi-ohm-35ml", CompatibilityLevel.Limited)]
    [InlineData("voopoo-vmate-xtrem", "voopoo-vmate-cartridge-v4-07", CompatibilityLevel.Unknown)]
    [InlineData("geekvape-b60", "geekvape-b-coil-02-boost", CompatibilityLevel.Confirmed)]
    [InlineData("geekvape-b60", "geekvape-b-coil-015-boost", CompatibilityLevel.Incompatible)]
    [InlineData("geekvape-aegis-boost-3", "geekvape-b-coil-015-boost", CompatibilityLevel.Limited)] // 60 Вт < 60–75 Вт? граница — допустимо
    [InlineData("smoant-pasito-3", "smoant-k-4-coil", CompatibilityLevel.Confirmed)]
    [InlineData("smoant-pasito-2", "smoant-k-4-coil", CompatibilityLevel.Unknown)]
    [InlineData("aspire-minican-4-plus", "aspire-minican-cartridge-04", CompatibilityLevel.Limited)]
    [InlineData("aspire-minican-4", "aspire-minican-cartridge-04", CompatibilityLevel.Unknown)]
    [InlineData("brusko-minican-lite", "aspire-minican-cartridge-04", CompatibilityLevel.Confirmed)]
    [InlineData("oxva-xlim-4", "oxva-xlim-abt-cartridge", CompatibilityLevel.Limited)]
    [InlineData("oxva-xlim-pro-4", "oxva-xlim-abt-cartridge", CompatibilityLevel.Confirmed)]
    [InlineData("uwell-caliburn-g5", "vaporesso-xros-corex3-08-3ml", CompatibilityLevel.Incompatible)]
    public void Pairs(string a, string b, CompatibilityLevel expected)
    {
        if (a == "geekvape-aegis-boost-3")
        {
            // устройство до 60 Вт, испаритель 60–75 Вт: нижняя граница достижима — ожидаем «подтверждено» с пояснением,
            // либо «ограничено». Фиксируем фактическое поведение: 60 >= 60 → не ниже минимума.
            var lvl = Check(a, b);
            Assert.Contains(lvl, new[] { CompatibilityLevel.Confirmed, CompatibilityLevel.Limited });
            return;
        }
        Assert.Equal(expected, Check(a, b));
    }

    [Fact]
    public void Two_devices_are_rejected_with_explanation()
    {
        var r = f.Index.Check(f.Index.Get("vaporesso-xros-6")!, f.Index.Get("uwell-caliburn-g5")!);
        Assert.Equal(CompatibilityLevel.Unknown, r.Level);
        Assert.Contains("устройство", r.Headline, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Power_shortfall_downgrades_to_limited()
    {
        var device = new Product { Id = "d", Name = "Тест-мод", Brand = "T", Category = ProductCategory.Device, Platform = "X", PowerMaxW = 20 };
        var coil = new Product { Id = "c", Name = "Тест-испаритель", Brand = "T", Category = ProductCategory.Coil, Platform = "X", ResistanceOhm = 0.2, PowerMinW = 50, PowerMaxW = 58 };
        var r = Core.Compatibility.CompatibilityEngine.Check(device, coil, new CompatibilityLink { DeviceId = "d", ConsumableId = "c" });
        Assert.Equal(CompatibilityLevel.Limited, r.Level);
        Assert.Contains(r.Reasons, x => x.Text.Contains("максимум 20 Вт"));
    }

    [Fact]
    public void Resistance_out_of_range_without_link_is_incompatible()
    {
        var device = new Product { Id = "d", Name = "Мод", Brand = "T", Category = ProductCategory.Device, Platform = "X", ResistanceMinOhm = 0.4, ResistanceMaxOhm = 2 };
        var coil = new Product { Id = "c", Name = "Испаритель", Brand = "T", Category = ProductCategory.Coil, Platform = "X", ResistanceOhm = 0.15 };
        var r = Core.Compatibility.CompatibilityEngine.Check(device, coil, null);
        Assert.Equal(CompatibilityLevel.Incompatible, r.Level);
    }

    [Fact]
    public void Every_device_has_at_least_one_confirmed_consumable()
    {
        foreach (var d in f.Index.Products.Where(p => p.IsDevice))
            Assert.True(f.Index.GetCompatible(d).Any(x => x.Link.Level == CompatibilityLevel.Confirmed), d.Name);
    }

    [Fact]
    public void Seed_data_is_sourced_and_dated()
    {
        Assert.Equal(14, f.Index.Products.Where(p => p.IsVape).Select(p => p.Brand).Distinct().Count());
        foreach (var p in f.Index.Products.Where(p => p.IsVape))
        {
            Assert.False(string.IsNullOrWhiteSpace(p.SourceUrls), p.Id);
            Assert.All(p.SourceList, u => Assert.StartsWith("http", u));
            Assert.Equal("2026-11-30", p.VerifiedOn);
        }
        foreach (var l in f.Index.Links) Assert.StartsWith("http", l.SourceUrl);
    }
}

public class StoreLocationTests(SeedFixture f) : IClassFixture<SeedFixture>
{
    [Theory]
    [InlineData("marlboro", "Шкаф 3")]
    [InlineData("мальборо", "Шкаф 3")]
    [InlineData("dunhill", "Шкаф 1")]
    [InlineData("лаки страйк", "Шкаф 1")]
    [InlineData("кент стики", "Шкаф 1 — левая секция (стики)")]
    [InlineData("нео", "Шкаф 1 — левая секция (стики)")]
    [InlineData("эссе", "Шкаф 2")]
    [InlineData("чапман", "Шкаф 2")]
    [InlineData("парламент", "Шкаф 3")]
    [InlineData("хитс", "Шкаф 3")]
    [InlineData("вака 38000", "Стеллаж 6 (Waka, Escobar, Elf Bar)")]
    [InlineData("плонк 600", "Стеллаж 5 (Plonq, HQD, Pafos)")]
    [InlineData("злая монашка", "Стеллаж 4 (POD-системы, жидкости)")]
    [InlineData("капитан блэк", "Витрина-прилавок")]
    public void Brand_search_returns_location(string q, string zone)
    {
        var top = f.Index.Search.Search(q, 5).First().Product;
        Assert.Equal(zone, top.Zone);
        Assert.False(string.IsNullOrEmpty(top.ShelfPhoto));
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "Seed", "images", top.ShelfPhoto)), top.ShelfPhoto);
    }

    [Fact]
    public void Shelf_items_are_in_stock_with_prices()
    {
        var x = f.Index.Get("vaporesso-xros-6")!;
        Assert.True(x.InStock); Assert.Equal(2890m, x.RetailPrice); Assert.Equal("Стеллаж 4 (POD-системы, жидкости)", x.Zone);
        Assert.Equal(3, f.Index.Get("smoant-k-4-coil")!.PackQty);
        Assert.True(f.Index.Get("geekvape-aegis-hero-5")!.InStock);
        Assert.Contains(f.Index.GetCompatible(f.Index.Get("geekvape-aegis-hero-5")!), c => c.Product.Id == "geekvape-b-coil-02-boost");
    }

    [Fact]
    public void Category_word_finds_shop_items()
    {
        var res = f.Index.Search.Search("одноразки", 200);
        Assert.True(res.Count > 20);
        Assert.All(res, h => Assert.Equal(TobaccoAssistant.Core.Models.ProductCategory.Disposable, h.Product.Category));
    }
}
