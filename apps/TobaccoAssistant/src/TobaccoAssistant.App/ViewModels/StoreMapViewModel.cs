using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.App.ViewModels;

public sealed record ShelfPhotoItem(string Path, Bitmap? Thumb, string Caption);

public sealed partial class ZoneItem : ObservableObject
{
    public required string Name { get; init; }
    public required IReadOnlyList<ProductItem> Items { get; init; }
    public required IReadOnlyList<ShelfPhotoItem> Photos { get; init; }
    public Bitmap? Cover => Photos.FirstOrDefault()?.Thumb;
    public string CountText => $"{Items.Count} {Fmt.Plural(Items.Count, "позиция", "позиции", "позиций")}";
    public string Preview => string.Join(", ", Items.Select(i => i.Brand).Distinct().Take(6)) + (Items.Select(i => i.Brand).Distinct().Count() > 6 ? "…" : "");
}

/// <summary>Карта магазина: зоны (шкафы, стеллажи, витрины), что где лежит, фото полок.</summary>
public sealed partial class StoreMapViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    public override string Title => "Где лежит";
    public override string NavKey => "map";
    public ObservableCollection<ZoneItem> Zones { get; } = [];
    [ObservableProperty] private ZoneItem? _selected;
    [ObservableProperty] private string _renameText = "";
    [ObservableProperty] private Bitmap? _overview;
    public string OverviewPath { get; private set; } = "";

    public StoreMapViewModel(MainViewModel main)
    {
        _main = main;
        Load();
    }

    public override void OnCatalogChanged() => Load();

    private static int ZoneOrder(string z) =>
        z.StartsWith("Шкаф 1") ? 1 : z.StartsWith("Шкаф 2") ? 2 : z.StartsWith("Шкаф 3") ? 3 :
        z.StartsWith("Витрина") ? 4 : z.StartsWith("Стеклянный") ? 5 : z.StartsWith("Шкаф с одноразками") ? 6 : 10;

    private void Load()
    {
        var keep = Selected?.Name;
        var cat = _main.App.Catalog;
        Zones.Clear();
        foreach (var g in cat.Index.Products.Where(p => p.Zone.Length > 0).GroupBy(p => p.Zone)
                     .OrderBy(g => ZoneOrder(g.Key)).ThenBy(g => g.Key, StringComparer.CurrentCulture))
        {
            var photos = g.Select(p => cat.ShelfPhotoPath(p)).Where(x => x != null).Distinct()
                .Select(path => new ShelfPhotoItem(path!, Services.ImageCache.Get(path, 480), g.Key)).ToList();
            Zones.Add(new ZoneItem
            {
                Name = g.Key,
                Items = g.OrderBy(p => p.Shelf, StringComparer.CurrentCulture).Select(p => _main.MakeItem(p)).ToList(),
                Photos = photos,
            });
        }
        OverviewPath = Path.Combine(cat.ImagesDirectory, "shelf-overview.jpg");
        Overview = File.Exists(OverviewPath) ? Services.ImageCache.Get(OverviewPath, 1200) : null;
        Selected = Zones.FirstOrDefault(z => z.Name == keep) ?? Zones.FirstOrDefault();
    }

    partial void OnSelectedChanged(ZoneItem? value) => RenameText = value?.Name ?? "";

    [RelayCommand] private void Open(ProductItem item) => _main.OpenProduct(item.Id);
    [RelayCommand] private void ViewPhoto(ShelfPhotoItem photo) => _main.OpenPhoto(photo.Path, photo.Caption);
    [RelayCommand] private void ViewOverview() => _main.OpenPhoto(OverviewPath, "Общий вид: шкафы 1, 2, 3 — слева направо");

    [RelayCommand]
    private void Rename()
    {
        if (Selected is null || string.IsNullOrWhiteSpace(RenameText) || RenameText.Trim() == Selected.Name) return;
        _main.RunSafe(() =>
        {
            var n = _main.App.Catalog.RenameZone(Selected.Name, RenameText.Trim());
            _main.Toast($"Зона переименована у {n} {Fmt.Plural(n, "товара", "товаров", "товаров")}");
        }, "Не удалось переименовать зону");
    }
}
