using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.App.ViewModels;

public sealed record SpecRow(string Label, string Value);
public sealed record KeySpec(string Label, string Value, string Icon);
public sealed record SourceLink(string Url, string Host);

/// <summary>Подробная страница товара с каталогом совместимых позиций.</summary>
public sealed partial class ProductViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    private readonly string _id;
    public override string Title => Product?.Name ?? "Товар";
    public override string NavKey => Product?.Category switch
    {
        ProductCategory.Device => "devices",
        ProductCategory.Cartridge => "cartridges",
        ProductCategory.Coil => "coils",
        _ => "all",
    };

    [ObservableProperty] private Product? _product;
    [ObservableProperty] private ProductItem? _item;
    [ObservableProperty] private Bitmap? _image;
    [ObservableProperty] private bool _isFavorite;
    public ObservableCollection<KeySpec> KeySpecs { get; } = [];
    public ObservableCollection<SpecRow> Specs { get; } = [];
    public ObservableCollection<string> Features { get; } = [];
    public ObservableCollection<SourceLink> Sources { get; } = [];
    public ObservableCollection<CompatItem> Compatible { get; } = [];
    public ObservableCollection<CompatItem> Unverified { get; } = [];
    [ObservableProperty] private string _compatTitle = "";
    [ObservableProperty] private string _compatSubtitle = "";
    [ObservableProperty] private bool _hasLimitations;
    [ObservableProperty] private bool _hasFeatures;
    [ObservableProperty] private bool _hasUnverified;
    [ObservableProperty] private bool _hasCompatible;
    [ObservableProperty] private string _verifiedText = "";
    [ObservableProperty] private string _sourceKindText = "";
    [ObservableProperty] private bool _hasSummary;
    [ObservableProperty] private Bitmap? _shelfImage;
    [ObservableProperty] private bool _isVape;
    [ObservableProperty] private bool _hasSources;
    public string? ShelfPhotoPath { get; private set; }
    /// <summary>Нет фото товара — в шапке показываем фото полки.</summary>
    [ObservableProperty] private bool _heroIsShelf;
    [ObservableProperty] private bool _showShelfInCard;

    public ProductViewModel(MainViewModel main, string id)
    {
        _main = main;
        _id = id;
        Load();
    }

    public override void OnCatalogChanged() => Load();

    private void Load()
    {
        var idx = _main.App.Catalog.Index;
        var p = idx.Get(_id);
        Product = p;
        if (p is null) return;
        Item = _main.MakeItem(p);
        IsFavorite = p.IsFavorite;
        HasSummary = !string.IsNullOrWhiteSpace(p.Summary);
        IsVape = p.IsVape;
        ShelfPhotoPath = _main.App.Catalog.ShelfPhotoPath(p);
        ShelfImage = Services.ImageCache.Get(ShelfPhotoPath, 1000);
        HeroIsShelf = !Item.HasImage && ShelfImage != null;
        ShowShelfInCard = ShelfImage != null && !HeroIsShelf;
        _ = LoadImageAsync();

        KeySpecs.Clear();
        if (!p.IsVape)
        {
            KeySpecs.Add(new("Где лежит", p.HasLocation ? p.Zone : "не указано", "IconMapPin"));
            KeySpecs.Add(new("Цена", p.RetailPrice is null ? "—" : Fmt.Money(p.RetailPrice), "IconTag"));
            KeySpecs.Add(new("Наличие", Item.StockText, "IconPackage"));
        }
        else if (p.IsDevice)
        {
            KeySpecs.Add(new("Аккумулятор", Item.Battery, "IconBattery"));
            KeySpecs.Add(new("Мощность", Fmt.Power(p), "IconZap"));
            KeySpecs.Add(new("Сопротивление", Fmt.Resistance(p), "IconOhm"));
            KeySpecs.Add(new("Картридж", Fmt.Capacity(p), "IconDroplet"));
        }
        else
        {
            KeySpecs.Add(new("Сопротивление", Fmt.Resistance(p), "IconOhm"));
            KeySpecs.Add(new("Рабочая мощность", Fmt.Power(p), "IconZap"));
            KeySpecs.Add(new("Объём", Fmt.Capacity(p), "IconDroplet"));
            KeySpecs.Add(new("В упаковке", p.PackQty is { } q ? $"{q} шт." : "—", "IconBox"));
        }

        Specs.Clear();
        void S(string label, string? value) { if (!string.IsNullOrWhiteSpace(value) && value != "—") Specs.Add(new(label, value)); }
        S("Полное название", p.Name);
        S("Производитель", p.Brand);
        S("Категория", p.Category.ToRussian());
        S("Где лежит", p.LocationText);
        S("Система / серия расходников", p.Platform);
        S(p.IsDevice ? "Поддерживаемое сопротивление" : "Сопротивление", Fmt.Resistance(p));
        S(p.IsDevice ? "Выходная мощность" : "Рабочая мощность", Fmt.Power(p));
        S("Объём", Fmt.Capacity(p));
        S("Аккумулятор", p.BatteryMah is { } b ? $"{b} мА·ч" : null);
        S("Тип заправки", p.FillType);
        S("Тип испарителя", p.CoilType);
        S("Количество в упаковке", p.PackQty is { } q2 ? $"{q2} шт." : null);
        if (Specs.All(s => s.Label != "Тип заправки") && p.IsConsumable) Specs.Add(new("Тип заправки", "не указан производителем"));
        if (Specs.All(s => s.Label != "Тип испарителя") && p.IsConsumable) Specs.Add(new("Тип испарителя", "не указан производителем"));
        S("Штрихкоды", string.Join(", ", p.BarcodeList));
        S("Розничная цена", p.RetailPrice is null ? null : Fmt.Money(p.RetailPrice));
        S("Наличие", Item.StockText);

        Features.Clear();
        foreach (var f in p.FeatureList) Features.Add(f);
        HasFeatures = Features.Count > 0;
        HasLimitations = !string.IsNullOrWhiteSpace(p.Limitations);

        Sources.Clear();
        foreach (var u in p.SourceList)
            Sources.Add(new SourceLink(u, Uri.TryCreate(u, UriKind.Absolute, out var uri) ? uri.Host.Replace("www.", "") : u));
        HasSources = Sources.Count > 0;
        VerifiedText = string.IsNullOrWhiteSpace(p.VerifiedOn) ? "Дата проверки не указана" : $"Проверено {FormatDate(p.VerifiedOn)}";
        SourceKindText = p.SourceKind switch
        {
            "official" => "Официальные данные производителя",
            "retailer" => "Данные продавцов (официальный сайт недоступен)",
            "mixed" => "Производитель + данные продавцов",
            "shop" => "По фото витрины магазина (место и цена)",
            _ => "Добавлено вручную",
        };

        Compatible.Clear();
        Unverified.Clear();
        foreach (var (other, link) in idx.GetCompatible(p, includeUnknown: true))
        {
            var ci = new CompatItem { Item = _main.MakeItem(other), Level = link.Level, Note = link.Note, SourceUrl = link.SourceUrl };
            if (link.Level == CompatibilityLevel.Unknown) Unverified.Add(ci); else Compatible.Add(ci);
        }
        HasCompatible = Compatible.Count > 0;
        HasUnverified = Unverified.Count > 0;
        CompatTitle = p.IsDevice ? "Совместимые расходники" : "Совместимые устройства";
        CompatSubtitle = Compatible.Count == 0
            ? "Подтверждённых совместимостей в базе нет"
            : $"{Compatible.Count} {Fmt.Plural(Compatible.Count, "позиция", "позиции", "позиций")} · нажмите на карточку, чтобы открыть товар";
        OnPropertyChanged(nameof(Title));
    }

    private async Task LoadImageAsync()
    {
        if (Product is null) return;
        var path = _main.App.Catalog.ImagePath(Product);
        Image = await Services.ImageCache.GetAsync(path, 900) ?? (HeroIsShelf ? ShelfImage : null);
    }

    private static string FormatDate(string iso)
        => DateTime.TryParse(iso, out var d) ? d.ToString("d MMMM yyyy", Fmt.Ru) : iso;

    [RelayCommand]
    private void ToggleFavorite()
    {
        if (Product is null) return;
        _main.RunSafe(() =>
        {
            var was = Product.IsFavorite;
            _main.App.Catalog.ToggleFavorite(Product);
            _main.Toast(was ? "Убрано из избранного" : "Добавлено в избранное");
        }, "Не удалось изменить избранное");
    }

    [RelayCommand] private void OpenRelated(CompatItem item) => _main.OpenProduct(item.Item.Id);
    [RelayCommand] private void Edit() => _main.OpenEditor(_id);
    [RelayCommand] private void ViewShelf() => _main.OpenPhoto(ShelfPhotoPath, Product?.LocationText ?? "");
    [RelayCommand] private Task OpenSource(SourceLink link) => _main.App.OpenUrlAsync(link.Url);

    [RelayCommand]
    private void CheckCompat()
    {
        if (Product is null) return;
        if (Product.IsDevice) _main.OpenCompat(Product.Id, null); else _main.OpenCompat(null, Product.Id);
    }

    [RelayCommand]
    private void ToggleStock()
    {
        if (Product is null) return;
        _main.RunSafe(() =>
        {
            var now = !Product.InStock;
            _main.App.Catalog.SetStock(Product, now, now ? Math.Max(Product.Quantity, 1) : 0);
            _main.Toast(now ? "Отмечено: есть в наличии" : "Отмечено: нет в наличии");
        }, "Не удалось изменить наличие");
    }
}
