using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.App.Services;
using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.App.ViewModels;

public sealed partial class LinkEditItem : ObservableObject
{
    public required ProductItem Other { get; init; }
    [ObservableProperty] private int _levelIndex; // порядок: Подтверждено, Ограничено, Несовместимо, Нет данных
    [ObservableProperty] private string _note = "";
    [ObservableProperty] private string _sourceUrl = "";

    public static readonly CompatibilityLevel[] Levels = [CompatibilityLevel.Confirmed, CompatibilityLevel.Limited, CompatibilityLevel.Incompatible, CompatibilityLevel.Unknown];
    public static IReadOnlyList<string> LevelNames { get; } = ["Подтверждено", "Ограничено", "Несовместимо", "Нет данных"];
    public IReadOnlyList<string> LevelOptions => LevelNames;
    public CompatibilityLevel Level => Levels[Math.Clamp(LevelIndex, 0, 3)];
}

/// <summary>Форма добавления/редактирования товара со всеми характеристиками, ценами, фото и совместимостью.</summary>
public sealed partial class EditorViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly Action _onSaved;
    private readonly string? _originalId;
    private Product _source;

    public bool IsNew => _originalId is null;
    public string Header => IsNew ? "Новый товар" : "Редактирование";

    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _brand = "";
    [ObservableProperty] private int _categoryIndex;
    [ObservableProperty] private string _platform = "";
    [ObservableProperty] private string _aliases = "";
    [ObservableProperty] private string _barcodes = "";
    [ObservableProperty] private string _zone = "";
    [ObservableProperty] private string _shelf = "";
    [ObservableProperty] private string _shelfPhoto = "";
    [ObservableProperty] private Bitmap? _shelfPreview;
    public IReadOnlyList<string> KnownZones { get; private set; } = [];
    [ObservableProperty] private string _resistance = "";
    [ObservableProperty] private string _resistanceMin = "";
    [ObservableProperty] private string _resistanceMax = "";
    [ObservableProperty] private string _resistanceText = "";
    [ObservableProperty] private string _powerMin = "";
    [ObservableProperty] private string _powerMax = "";
    [ObservableProperty] private string _capacity = "";
    [ObservableProperty] private string _capacityText = "";
    [ObservableProperty] private string _battery = "";
    [ObservableProperty] private string _fillType = "";
    [ObservableProperty] private string _coilType = "";
    [ObservableProperty] private string _packQty = "";
    [ObservableProperty] private string _summary = "";
    [ObservableProperty] private string _features = "";
    [ObservableProperty] private string _limitations = "";
    [ObservableProperty] private string _notes = "";
    [ObservableProperty] private string _sourceUrls = "";
    [ObservableProperty] private string _verifiedOn = "";
    [ObservableProperty] private bool _inStock;
    [ObservableProperty] private string _quantity = "0";
    [ObservableProperty] private string _purchasePrice = "";
    [ObservableProperty] private string _retailPrice = "";
    [ObservableProperty] private string _imageFile = "";
    [ObservableProperty] private Bitmap? _imagePreview;
    [ObservableProperty] private string _error = "";
    [ObservableProperty] private string _linkQuery = "";
    [ObservableProperty] private bool _linkListOpen;

    public IReadOnlyList<string> CategoryOptions { get; } = ProductCategoryExtensions.All.Select(c => c == ProductCategory.Device ? "POD-система (устройство)" : c.ToRussian()).ToList();
    public IReadOnlyList<string> KnownBrands { get; }
    public IReadOnlyList<string> KnownPlatforms { get; }
    public ObservableCollection<LinkEditItem> Links { get; } = [];
    public ObservableCollection<ProductItem> LinkMatches { get; } = [];
    public bool IsDevice => CategoryIndex == 0;
    public bool IsConsumable => CategoryIndex is 1 or 2;
    public bool IsVapeCategory => CategoryIndex is 0 or 1 or 2;
    public string LinksTitle => IsDevice ? "Совместимые расходники" : "Совместимые устройства";
    public string LinkHint => IsDevice ? "Найдите картридж или испаритель…" : "Найдите устройство…";
    public string Margin => Fmt.TryParseDouble(PurchasePrice, out var buy) && Fmt.TryParseDouble(RetailPrice, out var sell) && buy > 0
        ? $"Наценка: {Fmt.Money((decimal)(sell - buy))} ({(sell - buy) / buy * 100:0}%)"
        : "";

    public EditorViewModel(MainViewModel main, Product? product, ProductCategory? newCategory, Action onSaved)
    {
        _main = main;
        _onSaved = onSaved;
        var idx = main.App.Catalog.Index;
        KnownBrands = idx.Brands;
        KnownPlatforms = idx.Products.Select(p => p.Platform).Where(p => p.Length > 0).Distinct().OrderBy(p => p).ToList();
        _originalId = product?.Id;
        _source = product?.Clone() ?? new Product { Category = newCategory ?? ProductCategory.Device, VerifiedOn = DateTime.Today.ToString("yyyy-MM-dd"), SourceKind = "manual" };
        FillFrom(_source);
        if (product != null)
            foreach (var (other, link) in idx.GetCompatible(product, includeUnknown: true))
            {
                var raw = product.IsDevice ? idx.GetLink(product.Id, other.Id) : idx.GetLink(other.Id, product.Id);
                Links.Add(new LinkEditItem
                {
                    Other = main.MakeItem(other),
                    LevelIndex = Array.IndexOf(LinkEditItem.Levels, raw?.Level ?? link.Level),
                    Note = raw?.Note ?? "",
                    SourceUrl = raw?.SourceUrl ?? "",
                });
            }
        // несовместимые явные записи тоже показываем
        if (product != null)
            foreach (var l in idx.Links.Where(l => (l.DeviceId == product.Id || l.ConsumableId == product.Id) && l.Level == CompatibilityLevel.Incompatible))
            {
                var other = idx.Get(product.IsDevice ? l.ConsumableId : l.DeviceId);
                if (other != null && Links.All(x => x.Other.Id != other.Id))
                    Links.Add(new LinkEditItem { Other = main.MakeItem(other), LevelIndex = 2, Note = l.Note, SourceUrl = l.SourceUrl });
            }
    }

    private void FillFrom(Product p)
    {
        Name = p.Name; Brand = p.Brand; CategoryIndex = (int)p.Category; Platform = p.Platform; Aliases = p.Aliases; Barcodes = p.Barcodes;
        Zone = p.Zone; Shelf = p.Shelf; ShelfPhoto = p.ShelfPhoto;
        ShelfPreview = ImageCache.Get(_main.App.Catalog.ShelfPhotoPath(p), 480);
        KnownZones = _main.App.Catalog.Index.Products.Select(x => x.Zone).Where(z => z.Length > 0).Distinct().OrderBy(z => z).ToList();
        Resistance = Fmt.Inv(p.ResistanceOhm); ResistanceMin = Fmt.Inv(p.ResistanceMinOhm); ResistanceMax = Fmt.Inv(p.ResistanceMaxOhm);
        ResistanceText = p.ResistanceText; PowerMin = Fmt.Inv(p.PowerMinW); PowerMax = Fmt.Inv(p.PowerMaxW);
        Capacity = Fmt.Inv(p.CapacityMl); CapacityText = p.CapacityText; Battery = p.BatteryMah?.ToString(CultureInfo.InvariantCulture) ?? "";
        FillType = p.FillType; CoilType = p.CoilType; PackQty = p.PackQty?.ToString(CultureInfo.InvariantCulture) ?? "";
        Summary = p.Summary; Features = p.Features; Limitations = p.Limitations; Notes = p.Notes;
        SourceUrls = p.SourceUrls; VerifiedOn = p.VerifiedOn; InStock = p.InStock; Quantity = p.Quantity.ToString(CultureInfo.InvariantCulture);
        PurchasePrice = p.PurchasePrice?.ToString(CultureInfo.InvariantCulture) ?? "";
        RetailPrice = p.RetailPrice?.ToString(CultureInfo.InvariantCulture) ?? "";
        ImageFile = p.ImageFile;
        ImagePreview = ImageCache.Get(_main.App.Catalog.ImagePath(p), 480);
    }

    partial void OnCategoryIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsDevice));
        OnPropertyChanged(nameof(IsConsumable));
        OnPropertyChanged(nameof(IsVapeCategory));
        OnPropertyChanged(nameof(LinksTitle));
        OnPropertyChanged(nameof(LinkHint));
    }
    partial void OnPurchasePriceChanged(string value) => OnPropertyChanged(nameof(Margin));
    partial void OnRetailPriceChanged(string value) => OnPropertyChanged(nameof(Margin));

    partial void OnLinkQueryChanged(string value)
    {
        LinkMatches.Clear();
        if (!string.IsNullOrWhiteSpace(value))
        {
            var wantDevices = !IsDevice;
            foreach (var h in _main.App.Catalog.Index.Search.Search(value, 80)
                         .Where(h => h.Product.IsDevice == wantDevices && h.Product.Id != _originalId && Links.All(l => l.Other.Id != h.Product.Id))
                         .Take(8))
                LinkMatches.Add(_main.MakeItem(h.Product, h.Highlights));
        }
        LinkListOpen = LinkMatches.Count > 0;
    }

    [RelayCommand]
    private void AddLink(ProductItem? item)
    {
        if (item is null) return;
        Links.Insert(0, new LinkEditItem { Other = item, LevelIndex = 0 });
        LinkQuery = "";
        LinkListOpen = false;
    }

    [RelayCommand] private void RemoveLink(LinkEditItem item) => Links.Remove(item);

    [RelayCommand]
    private async Task PickImage()
    {
        await _main.RunSafeAsync(async () =>
        {
            var path = await _main.App.PickOpenFileAsync("Выберите фотографию товара", ("Изображения", ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"]));
            if (path is null) return;
            var id = _originalId ?? _main.App.Catalog.NewId(Brand, Name.Length > 0 ? Name : "product");
            ImageFile = _main.App.Catalog.ImportImage(path, id);
            ImagePreview = ImageCache.Get(Path.Combine(_main.App.Catalog.ImagesDirectory, ImageFile), 480);
            _main.Toast("Фото загружено. Не забудьте сохранить товар");
        }, "Не удалось загрузить фото");
    }

    [RelayCommand]
    private async Task PickShelfPhoto()
    {
        await _main.RunSafeAsync(async () =>
        {
            var path = await _main.App.PickOpenFileAsync("Фото полки или шкафа", ("Изображения", ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"]));
            if (path is null) return;
            ShelfPhoto = _main.App.Catalog.ImportImage(path, "shelf-" + (_originalId ?? "new"));
            ShelfPreview = ImageCache.Get(Path.Combine(_main.App.Catalog.ImagesDirectory, ShelfPhoto), 480);
        }, "Не удалось загрузить фото полки");
    }

    [RelayCommand]
    private void RemoveImage()
    {
        ImageFile = "";
        ImagePreview = null;
    }

    private static bool TryNum(string s, string field, List<string> errors, out double? value, double min = 0, double max = 100000)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(s)) return true;
        if (!Fmt.TryParseDouble(s, out var v) || v < min || v > max) { errors.Add($"«{field}»: введите число от {min} до {max}"); return false; }
        value = v;
        return true;
    }

    [RelayCommand]
    private void Save()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Name)) errors.Add("Укажите название");
        if (string.IsNullOrWhiteSpace(Brand)) errors.Add("Укажите производителя");
        TryNum(Resistance, "Сопротивление", errors, out var r, 0.01, 10);
        TryNum(ResistanceMin, "Сопротивление от", errors, out var rmin, 0.01, 10);
        TryNum(ResistanceMax, "Сопротивление до", errors, out var rmax, 0.01, 10);
        TryNum(PowerMin, "Мощность от", errors, out var pmin, 0, 1000);
        TryNum(PowerMax, "Мощность до", errors, out var pmax, 0, 1000);
        TryNum(Capacity, "Объём", errors, out var cap, 0, 100);
        TryNum(Battery, "Аккумулятор", errors, out var bat, 0, 20000);
        TryNum(PackQty, "Количество в упаковке", errors, out var pack, 1, 1000);
        TryNum(Quantity, "Количество на складе", errors, out var qty, 0, 1_000_000);
        TryNum(PurchasePrice, "Закупочная цена", errors, out var buy, 0, 10_000_000);
        TryNum(RetailPrice, "Розничная цена", errors, out var sell, 0, 10_000_000);
        if (pmin is not null && pmax is not null && pmin > pmax) errors.Add("Мощность «от» больше, чем «до»");
        if (rmin is not null && rmax is not null && rmin > rmax) errors.Add("Сопротивление «от» больше, чем «до»");
        foreach (var u in SourceUrls.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (!Uri.TryCreate(u, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
                errors.Add($"Источник «{u}» — не ссылка (должен начинаться с http:// или https://)");
        foreach (var code in Barcodes.Split(['\n', ';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (_main.App.Catalog.Index.FindByBarcode(code) is { } other && other.Id != _originalId)
                errors.Add($"Штрихкод {code} уже привязан к «{other.Name}»");
        if (errors.Count > 0)
        {
            Error = string.Join("\n", errors);
            _main.Toast("Проверьте поля формы", "error");
            return;
        }
        Error = "";

        var p = _source.Clone();
        p.Name = Name.Trim(); p.Brand = Brand.Trim(); p.Category = (ProductCategory)CategoryIndex; p.Platform = Platform.Trim(); p.Aliases = Aliases.Trim();
        p.Zone = Zone.Trim(); p.Shelf = Shelf.Trim(); p.ShelfPhoto = ShelfPhoto;
        p.Barcodes = string.Join("\n", Barcodes.Split(['\n', ';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Core.Barcode.Normalize).Where(b => b.Length > 0).Distinct());
        p.ResistanceOhm = IsConsumable ? r : null;
        p.ResistanceMinOhm = IsDevice ? rmin : null; p.ResistanceMaxOhm = IsDevice ? rmax : null;
        p.ResistanceText = ResistanceText.Trim(); p.PowerMinW = pmin; p.PowerMaxW = pmax;
        p.CapacityMl = cap; p.CapacityText = CapacityText.Trim(); p.BatteryMah = bat is null ? null : (int)bat;
        p.FillType = FillType.Trim(); p.CoilType = CoilType.Trim(); p.PackQty = pack is null ? null : (int)pack;
        p.Summary = Summary.Trim(); p.Features = Features.Trim(); p.Limitations = Limitations.Trim(); p.Notes = Notes.Trim();
        p.SourceUrls = SourceUrls.Trim(); p.VerifiedOn = VerifiedOn.Trim();
        p.InStock = InStock; p.Quantity = (int)(qty ?? 0);
        p.PurchasePrice = buy is null ? null : Math.Round((decimal)buy, 2);
        p.RetailPrice = sell is null ? null : Math.Round((decimal)sell, 2);
        if (p.ImageFile != ImageFile) { p.ImageFile = ImageFile; p.ImageSource = ImageFile.Length > 0 ? "Загружено пользователем" : ""; }
        if (IsNew) { p.Id = _main.App.Catalog.NewId(p.Brand, p.Name); p.CreatedAt = DateTime.UtcNow; }

        var links = Links.Select(l => new CompatibilityLink
        {
            DeviceId = p.IsDevice ? p.Id : l.Other.Id,
            ConsumableId = p.IsDevice ? l.Other.Id : p.Id,
            Level = l.Level,
            Note = l.Note.Trim(),
            SourceUrl = l.SourceUrl.Trim(),
        }).ToList();
        // связи должны соединять устройство с расходником
        links = links.Where(l => _main.App.Catalog.Index.Get(p.IsDevice ? l.ConsumableId : l.DeviceId) is { } o && o.IsDevice != p.IsDevice).ToList();

        _main.RunSafe(() =>
        {
            _main.App.Catalog.Save(p, links, _originalId);
            ImageCache.Invalidate(_main.App.Catalog.ImagePath(p));
            _source = p;
            _main.Toast(IsNew ? $"Товар «{p.Name}» добавлен" : "Изменения сохранены");
            _onSaved();
        }, "Не удалось сохранить товар");
    }

    public string? SavedId => _source.Id.Length > 0 ? _source.Id : null;
}
