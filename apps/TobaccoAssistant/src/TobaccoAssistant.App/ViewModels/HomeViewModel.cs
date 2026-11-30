using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.App.ViewModels;

public sealed record StatTile(string Value, string Label, string Icon, string NavKey);

public sealed partial class HomeViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    public override string Title => "Главная";
    public override string NavKey => "home";

    public ObservableCollection<StatTile> Stats { get; } = [];
    public ObservableCollection<ProductItem> Recent { get; } = [];
    public ObservableCollection<ProductItem> Featured { get; } = [];
    public ObservableCollection<ProductItem> LowStock { get; } = [];
    public string Greeting { get; }
    public bool HasRecent => Recent.Count > 0;
    public bool HasLowStock => LowStock.Count > 0;
    public string DataNote { get; private set; } = "";

    /// <summary>Позиции, с которых начинали наполнение базы (по фото заказчика).</summary>
    private static readonly string[] FeaturedIds =
    [
        "vaporesso-xros-corex3-12-2ml", "vaporesso-xros-corex3-08-3ml", "voopoo-vmate-cartridge-v4-07",
        "geekvape-b-coil-04-boost", "geekvape-b-coil-02-boost", "smoant-k-4-coil", "aspire-minican-cartridge-04",
    ];

    public HomeViewModel(MainViewModel main)
    {
        _main = main;
        var h = DateTime.Now.Hour;
        Greeting = h switch { < 5 => "Доброй ночи", < 12 => "Доброе утро", < 18 => "Добрый день", _ => "Добрый вечер" };
        Load();
    }

    public override void OnCatalogChanged() => Load();

    private void Load()
    {
        var idx = _main.App.Catalog.Index;
        var ps = idx.Products;
        Stats.Clear();
        Stats.Add(new($"{ps.Count(p => p.IsDevice)}", "POD-систем", "IconDevice", "devices"));
        Stats.Add(new($"{ps.Count(p => p.Category == ProductCategory.Cartridge)}", "Картриджей", "IconCartridge", "cartridges"));
        Stats.Add(new($"{ps.Count(p => p.Category == ProductCategory.Coil)}", "Испарителей", "IconCoil", "coils"));
        Stats.Add(new($"{idx.Links.Count}", "Связей совместимости", "IconLink", "compat"));
        Stats.Add(new($"{idx.Brands.Count}", "Брендов", "IconTag", "brands"));
        Stats.Add(new($"{ps.Count(p => p.InStock)}", "В наличии", "IconPackage", "all"));

        Recent.Clear();
        foreach (var id in _main.App.Settings.Current.RecentProductIds)
            if (idx.Get(id) is { } p && Recent.Count < 6) Recent.Add(_main.MakeItem(p));
        Featured.Clear();
        foreach (var id in FeaturedIds)
            if (idx.Get(id) is { } p) Featured.Add(_main.MakeItem(p));
        LowStock.Clear();
        foreach (var p in ps.Where(p => p.InStock && p.Quantity is > 0 and <= 2).Take(6))
            LowStock.Add(_main.MakeItem(p));
        var verified = ps.Select(p => p.VerifiedOn).Where(v => v.Length > 0).DefaultIfEmpty("").Max();
        DataNote = $"Данные проверены по официальным источникам: {verified}. У каждого товара указаны ссылки на источник.";
        OnPropertyChanged(nameof(HasRecent));
        OnPropertyChanged(nameof(HasLowStock));
        OnPropertyChanged(nameof(DataNote));
    }

    [RelayCommand] private void Open(ProductItem item) => _main.OpenProduct(item.Id);
    [RelayCommand] private void Go(string key) => _main.Navigate(key);
    [RelayCommand] private void AddProduct() => _main.OpenEditor(null, ProductCategory.Device);
    [RelayCommand] private void QuickSearch(string q) { _main.SearchText = q; _main.OpenSearch(q); }
}
