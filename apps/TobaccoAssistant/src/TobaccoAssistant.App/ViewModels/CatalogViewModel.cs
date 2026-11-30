using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.App.ViewModels;

public enum CatalogMode { All, Devices, Cartridges, Coils, Favorites, Shop }

/// <summary>Каталог с фильтрами (производитель, категория, сопротивление, объём, мощность, наличие) и двумя видами отображения.</summary>
public sealed partial class CatalogViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    private readonly CatalogMode _mode;
    private bool _suspend;

    public override string Title => _brandPreset != null ? _brandPreset : _mode switch
    {
        CatalogMode.Devices => "POD-системы",
        CatalogMode.Cartridges => "Картриджи",
        CatalogMode.Coils => "Испарители",
        CatalogMode.Favorites => "Избранное",
        CatalogMode.Shop => "Табак и одноразки",
        _ => "Все товары",
    };
    public override string NavKey => _brandPreset != null ? "brands" : _mode switch
    {
        CatalogMode.Devices => "devices",
        CatalogMode.Cartridges => "cartridges",
        CatalogMode.Coils => "coils",
        CatalogMode.Favorites => "favorites",
        CatalogMode.Shop => "shop",
        _ => "all",
    };
    private readonly string? _brandPreset;

    public string Subtitle => _mode switch
    {
        CatalogMode.Favorites => "Товары, отмеченные звёздочкой — быстрый доступ к самому продаваемому",
        CatalogMode.Devices => "Устройства и их совместимые расходники",
        CatalogMode.Cartridges => "Сменные картриджи (поды)",
        CatalogMode.Coils => "Сменные испарители",
        CatalogMode.Shop => "Сигареты, стики, одноразки, жидкости, снюс и табак для кальяна — с местом на полке",
        _ => _brandPreset != null ? $"Весь ассортимент {_brandPreset} в базе" : "Полный каталог устройств и расходников",
    };

    public ObservableCollection<ProductItem> Items { get; } = [];
    public ObservableCollection<FilterOption> Brands { get; } = [];
    public ObservableCollection<FilterOption> Categories { get; } = [];
    public ObservableCollection<FilterOption> Resistances { get; } = [];
    public ObservableCollection<FilterOption> Capacities { get; } = [];
    public bool ShowCategoryFilter => _mode is CatalogMode.All or CatalogMode.Favorites or CatalogMode.Shop;

    [ObservableProperty] private string _filterText = "";
    [ObservableProperty] private string _powerText = "";
    [ObservableProperty] private int _stockFilter; // 0 все, 1 в наличии, 2 нет
    [ObservableProperty] private int _sortIndex;
    [ObservableProperty] private bool _isTable;
    [ObservableProperty] private bool _filtersVisible = true;
    [ObservableProperty] private ProductItem? _selectedRow;
    [ObservableProperty] private string _countText = "";
    [ObservableProperty] private bool _isEmpty;
    [ObservableProperty] private string _emptyText = "";

    public IReadOnlyList<string> SortOptions { get; } = ["Рекомендуемые", "По производителю", "По названию", "По сопротивлению", "По цене", "Сначала в наличии", "По числу совместимых"];

    public CatalogViewModel(MainViewModel main, CatalogMode mode, string? brand = null)
    {
        _main = main;
        _mode = mode;
        _brandPreset = brand;
        _isTable = main.App.Settings.Current.CatalogViewMode == "table";
        BuildFilters();
        Apply();
    }

    public override void OnNavigatedTo() => SelectedRow = null;

    public override void OnCatalogChanged()
    {
        BuildFilters();
        Apply();
    }

    private IEnumerable<Product> Base()
    {
        var all = _main.App.Catalog.Index.Products.AsEnumerable();
        all = _mode switch
        {
            CatalogMode.Devices => all.Where(p => p.Category == ProductCategory.Device),
            CatalogMode.Cartridges => all.Where(p => p.Category == ProductCategory.Cartridge),
            CatalogMode.Coils => all.Where(p => p.Category == ProductCategory.Coil),
            CatalogMode.Favorites => all.Where(p => p.IsFavorite),
            CatalogMode.Shop => all.Where(p => !p.IsVape),
            _ => all,
        };
        return all;
    }

    private void BuildFilters()
    {
        _suspend = true;
        var keepBrands = Brands.Where(b => b.IsChecked).Select(b => (string)b.Value).ToHashSet();
        if (_brandPreset != null && keepBrands.Count == 0) keepBrands.Add(_brandPreset);
        var keepCats = Categories.Where(b => b.IsChecked).Select(b => (ProductCategory)b.Value).ToHashSet();
        var keepRes = Resistances.Where(b => b.IsChecked).Select(b => (double)b.Value).ToHashSet();
        var keepCap = Capacities.Where(b => b.IsChecked).Select(b => (double)b.Value).ToHashSet();
        var items = Base().ToList();

        Brands.Clear();
        foreach (var g in items.GroupBy(p => p.Brand).OrderBy(g => g.Key))
            Brands.Add(new FilterOption(g.Key, g.Key, g.Count(), Apply) { IsChecked = keepBrands.Contains(g.Key) });
        Categories.Clear();
        foreach (var c in ProductCategoryExtensions.All)
        {
            var n = items.Count(p => p.Category == c);
            if (n > 0) Categories.Add(new FilterOption(c.ToRussianPlural(), c, n, Apply) { IsChecked = keepCats.Contains(c) });
        }
        Resistances.Clear();
        foreach (var g in items.Where(p => p.ResistanceOhm != null).GroupBy(p => p.ResistanceOhm!.Value).OrderBy(g => g.Key))
            Resistances.Add(new FilterOption($"{Fmt.Num(g.Key)} Ом", g.Key, g.Count(), Apply) { IsChecked = keepRes.Contains(g.Key) });
        Capacities.Clear();
        foreach (var g in items.Where(p => p.CapacityMl != null && p.IsConsumable).GroupBy(p => p.CapacityMl!.Value).OrderBy(g => g.Key))
            Capacities.Add(new FilterOption($"{Fmt.Num(g.Key)} мл", g.Key, g.Count(), Apply) { IsChecked = keepCap.Contains(g.Key) });
        _suspend = false;
    }

    partial void OnFilterTextChanged(string value) => Apply();
    partial void OnPowerTextChanged(string value) => Apply();
    partial void OnStockFilterChanged(int value) => Apply();
    partial void OnSortIndexChanged(int value) => Apply();
    partial void OnIsTableChanged(bool value)
    {
        _main.App.Settings.Current.CatalogViewMode = value ? "table" : "grid";
        _main.App.Settings.Save();
    }
    partial void OnSelectedRowChanged(ProductItem? value)
    {
        if (value is null) return;
        _main.OpenProduct(value.Id);
    }

    public void Apply()
    {
        if (_suspend) return;
        var idx = _main.App.Catalog.Index;
        IEnumerable<Product> q = Base();
        var brands = Brands.Where(b => b.IsChecked).Select(b => (string)b.Value).ToHashSet();
        if (brands.Count > 0) q = q.Where(p => brands.Contains(p.Brand));
        var cats = Categories.Where(b => b.IsChecked).Select(b => (ProductCategory)b.Value).ToHashSet();
        if (cats.Count > 0) q = q.Where(p => cats.Contains(p.Category));
        var res = Resistances.Where(b => b.IsChecked).Select(b => (double)b.Value).ToHashSet();
        if (res.Count > 0) q = q.Where(p => p.ResistanceOhm is { } r && res.Contains(r));
        var caps = Capacities.Where(b => b.IsChecked).Select(b => (double)b.Value).ToHashSet();
        if (caps.Count > 0) q = q.Where(p => p.CapacityMl is { } c && caps.Contains(c));
        if (Fmt.TryParseDouble(PowerText, out var w))
            q = q.Where(p => (p.PowerMinW ?? 0) <= w + 0.001 && (p.PowerMaxW ?? p.PowerMinW ?? -1) >= w - 0.001);
        q = StockFilter switch { 1 => q.Where(p => p.InStock), 2 => q.Where(p => !p.InStock), _ => q };

        Dictionary<string, Core.Search.SearchHit>? hits = null;
        if (!string.IsNullOrWhiteSpace(FilterText))
        {
            hits = idx.Search.Search(FilterText, 1000).ToDictionary(h => h.Product.Id);
            q = q.Where(p => hits.ContainsKey(p.Id));
        }

        var list = q.ToList();
        list = SortIndex switch
        {
            1 => list.OrderBy(p => p.Brand).ThenBy(p => p.Category).ThenBy(p => p.Name).ToList(),
            2 => list.OrderBy(p => p.Name).ToList(),
            3 => list.OrderBy(p => p.ResistanceOhm ?? p.ResistanceMinOhm ?? 99).ThenBy(p => p.Name).ToList(),
            4 => list.OrderBy(p => p.RetailPrice ?? decimal.MaxValue).ThenBy(p => p.Name).ToList(),
            5 => list.OrderByDescending(p => p.InStock).ThenByDescending(p => p.Quantity).ThenBy(p => p.Name).ToList(),
            6 => list.OrderByDescending(idx.CountCompatible).ThenBy(p => p.Name).ToList(),
            // «Рекомендуемые»: при фильтре по тексту — по релевантности; иначе в наличии → с фото → устройства → бренд
            _ => hits != null ? list.OrderByDescending(p => hits[p.Id].Score).ToList()
                 : list.OrderByDescending(p => p.InStock).ThenByDescending(p => p.IsFavorite)
                       .ThenByDescending(p => !string.IsNullOrEmpty(p.ImageFile)).ThenBy(p => p.Category)
                       .ThenBy(p => p.Brand).ThenBy(p => p.Name).ToList(),
        };

        Items.Clear();
        foreach (var p in list)
            Items.Add(_main.MakeItem(p, hits != null && hits.TryGetValue(p.Id, out var h) ? h.Highlights : null));

        CountText = $"{list.Count} {Fmt.Plural(list.Count, "товар", "товара", "товаров")}";
        IsEmpty = list.Count == 0;
        EmptyText = _mode == CatalogMode.Favorites && !Base().Any()
            ? "Здесь появятся товары, отмеченные звёздочкой на странице товара"
            : "По выбранным фильтрам ничего не найдено";
        OnPropertyChanged(nameof(HasActiveFilters));
    }

    public bool HasActiveFilters => Brands.Any(b => b.IsChecked) || Categories.Any(b => b.IsChecked) || Resistances.Any(b => b.IsChecked)
                                    || Capacities.Any(b => b.IsChecked) || StockFilter != 0 || !string.IsNullOrWhiteSpace(PowerText) || !string.IsNullOrWhiteSpace(FilterText);

    [RelayCommand]
    private void ResetFilters()
    {
        _suspend = true;
        foreach (var f in Brands.Concat(Categories).Concat(Resistances).Concat(Capacities)) f.IsChecked = false;
        FilterText = ""; PowerText = ""; StockFilter = 0;
        _suspend = false;
        Apply();
    }

    [RelayCommand] private void Open(ProductItem item) => _main.OpenProduct(item.Id);
    [RelayCommand] private void SetGrid() => IsTable = false;
    [RelayCommand] private void SetTable() => IsTable = true;
    [RelayCommand] private void ToggleFilters() => FiltersVisible = !FiltersVisible;
    [RelayCommand] private void SetStock(string v) => StockFilter = int.Parse(v);
}
