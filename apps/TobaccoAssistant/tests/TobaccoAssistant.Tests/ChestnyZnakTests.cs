using Microsoft.Data.Sqlite;
using TobaccoAssistant.Core;

namespace TobaccoAssistant.Tests;

/// <summary>Сканирование кодов маркировки «Честный знак» 2D-сканером (DataMatrix на пачках и блоках).</summary>
public class ChestnyZnakTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ta-cz-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Theory]
    // блок / одноразка / жидкость: 01 + GTIN-14 + 21 + серия, разделитель GS
    [InlineData("0104006381333931215Ab3!x\u001d93abcd", "04006381333931")]
    [InlineData("]d20104006381333931215Ab3!x\u001d93abcd", "04006381333931")]
    // пачка сигарет: 14 цифр GTIN + 7 символов серии + МРЦ + криптохвост
    [InlineData("04006381333931-Ab3!xYAAAbcdE", "04006381333931")]
    public void Extracts_gtin(string raw, string gtin) => Assert.Equal(gtin, Barcode.ExtractGtin(raw));

    [Theory]
    [InlineData("4006381333931")]       // обычный EAN-13 — не маркировка
    [InlineData("040063813339311234567")] // одни цифры — не пачка
    [InlineData("")]
    public void Plain_codes_are_not_marking(string raw) => Assert.Null(Barcode.ExtractGtin(raw));

    [Fact]
    public void FromScan_gives_ean13()
    {
        Assert.Equal("4006381333931", Barcode.FromScan("0104006381333931215Ab3!x\u001d93abcd"));
        Assert.Equal("4006381333931", Barcode.FromScan(" 4006381333931\r"));
    }

    [Fact]
    public void Marking_code_finds_product_by_ean()
    {
        var svc = TestHost.Create(_dir);
        svc.Initialize();
        var p = svc.Index.Get("vaporesso-xros-corex3-08-3ml")!;
        svc.AssignBarcode(p, "4006381333931");
        Assert.Equal(p.Id, svc.Index.FindByBarcode("0104006381333931215Ab3!x\u001d93abcd")?.Id);
        Assert.Equal(p.Id, svc.Index.FindByBarcode("04006381333931-Ab3!xYAAAbcdE")?.Id);
    }
}
