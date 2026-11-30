using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.App.ViewModels;

public sealed class BrandItem
{
    public required string Name { get; init; }
    public int Devices { get; init; }
    public int Consumables { get; init; }
    public int InStock { get; init; }
    public string Lines { get; init; } = "";
    public Bitmap? Image { get; init; }
    public string CountsText => $"{Devices} {Fmt.Plural(Devices, "устройство", "устройства", "устройств")} · {Consumables} {Fmt.Plural(Consumables, "расходник", "расходника", "расходников")}";
    public string StockText => InStock > 0 ? $"{InStock} в наличии" : "Нет в наличии";
    public bool HasStock => InStock > 0;
    public string Monogram => Name[..1].ToUpperInvariant();
}

public sealed partial class BrandsViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    public override string Title => "Бренды";
    public override string NavKey => "brands";
    public ObservableCollection<BrandItem> Brands { get; } = [];

    public BrandsViewModel(MainViewModel main)
    {
        _main = main;
        Load();
    }

    public override void OnCatalogChanged() => Load();

    private void Load()
    {
        Brands.Clear();
        var cat = _main.App.Catalog;
        foreach (var g in cat.Index.Products.GroupBy(p => p.Brand).OrderBy(g => g.Key))
        {
            var withImg = g.Where(p => p.IsDevice).Select(p => cat.ImagePath(p)).FirstOrDefault(x => x != null)
                          ?? g.Select(p => cat.ImagePath(p)).FirstOrDefault(x => x != null);
            Brands.Add(new BrandItem
            {
                Name = g.Key,
                Devices = g.Count(p => p.IsDevice),
                Consumables = g.Count(p => p.IsConsumable),
                InStock = g.Count(p => p.InStock),
                Lines = string.Join(" · ", g.Select(p => p.Platform).Where(x => x.Length > 0).Distinct().Take(4)),
                Image = Services.ImageCache.Get(withImg, 360),
            });
        }
    }

    [RelayCommand] private void Open(BrandItem b) => _main.OpenBrand(b.Name);
}
