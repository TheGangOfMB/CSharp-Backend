using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Tests;

public class SearchTests(SeedFixture f) : IClassFixture<SeedFixture>
{
    private IReadOnlyList<Product> Find(string q, int take = 50) => f.Index.Search.Search(q, take).Select(h => h.Product).ToList();

    [Theory]
    [InlineData("иксрос")]
    [InlineData("xros")]
    [InlineData("хрос")]
    [InlineData("XROS")]
    [InlineData("xrоs")] // кириллическая «о» внутри латиницы
    [InlineData("вапорессо")]
    [InlineData("vaporeso xros")] // опечатка
    public void Xros_variants_find_xros_products(string q)
    {
        var res = Find(q);
        Assert.NotEmpty(res);
        Assert.All(res.Take(5), p => Assert.Equal("XROS", p.Platform));
    }

    [Theory]
    [InlineData("xros 0.8")]
    [InlineData("xros 0,8")]
    [InlineData("иксрос 0.8")]
    [InlineData("хрос 08")]
    public void Xros_with_resistance_returns_08_pods_first(string q)
    {
        var res = Find(q);
        Assert.True(res.Count >= 2);
        Assert.All(res.Take(2), p => { Assert.Equal(0.8, p.ResistanceOhm); Assert.Equal("XROS", p.Platform); });
    }

    [Fact]
    public void Device_query_shows_device_and_compatible_consumables()
    {
        var r = f.Index.Search.SmartSearch("xros 6", p => f.Index.GetCompatible(p));
        Assert.NotNull(r.Best);
        Assert.Equal("vaporesso-xros-6", r.Best!.Product.Id);
        Assert.Equal(8, r.Related.Count);
        Assert.All(r.Related, x => Assert.True(x.Product.IsConsumable));
    }

    [Fact]
    public void Consumable_query_shows_compatible_devices()
    {
        var r = f.Index.Search.SmartSearch("vmate cartridge v4 0.7", p => f.Index.GetCompatible(p));
        Assert.NotNull(r.Best);
        Assert.Equal("voopoo-vmate-cartridge-v4-07", r.Best!.Product.Id);
        Assert.Contains(r.Related, x => x.Product.Id == "voopoo-vmate-max2");
        Assert.All(r.Related, x => Assert.True(x.Product.IsDevice));
    }

    [Theory]
    [InlineData("калибурн г5", "uwell-caliburn-g5")]
    [InlineData("caliburn g5 lite", "uwell-caliburn-g5-lite")]
    [InlineData("k-4", "smoant-k-4-coil")]
    [InlineData("смоант к4", "smoant-k-4-coil")]
    [InlineData("b0.4", "geekvape-b-coil-04-boost")]
    [InlineData("гиквейп б 0.2", "geekvape-b-coil-02-boost")]
    [InlineData("minican 0.4", "aspire-minican-cartridge-04")]
    [InlineData("миникан 6", "brusko-minican-6")]
    [InlineData("икслим про 4", "oxva-xlim-pro-4")]
    [InlineData("argus g4 mini", "voopoo-argus-g4-mini")]
    [InlineData("pasito 3", "smoant-pasito-3")]
    [InlineData("пасито 3", "smoant-pasito-3")]
    [InlineData("джеллибокс", "rincoe-jellybox-nano-3")]
    [InlineData("vmat", "voopoo-vmate-i3")] // неполное слово — любой VMATE в топе
    public void Finds_expected_product_near_top(string q, string expectedId)
    {
        var res = Find(q, 10);
        if (q == "vmat")
        {
            Assert.All(res.Take(3), p => Assert.Contains("VMATE", p.Name));
            return;
        }
        Assert.Contains(res.Take(3), p => p.Id == expectedId);
    }

    [Fact]
    public void Category_word_filters_results()
    {
        var res = Find("картридж иксрос");
        Assert.NotEmpty(res);
        Assert.All(res.Take(8), p => Assert.Equal(ProductCategory.Cartridge, p.Category));
    }

    [Fact]
    public void Highlights_point_into_name()
    {
        var hit = f.Index.Search.Search("xros 6").First();
        Assert.NotEmpty(hit.Highlights);
        foreach (var h in hit.Highlights)
            Assert.True(h.Start >= 0 && h.Start + h.Length <= hit.Product.Name.Length);
        var marked = string.Concat(hit.Highlights.Select(h => hit.Product.Name.Substring(h.Start, h.Length)));
        Assert.Contains("XROS", marked);
    }

    [Fact]
    public void Garbage_query_returns_nothing()
    {
        Assert.Empty(Find("абвгджз"));
        Assert.Empty(Find(""));
    }

    [Fact]
    public void Search_is_fast()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 200; i++) f.Index.Search.Search(i % 2 == 0 ? "иксрос 0.8" : "калибурн");
        sw.Stop();
        Assert.True(sw.ElapsedMilliseconds / 200.0 < 15, $"Средний поиск {sw.ElapsedMilliseconds / 200.0:F1} мс");
    }
}
