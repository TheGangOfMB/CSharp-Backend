using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using TobaccoAssistant.App.Services;
using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Core.Search;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.App.ViewModels;

/// <summary>Представление товара для карточек, таблиц и списков.</summary>
public sealed partial class ProductItem : ObservableObject
{
    public Product Product { get; }
    private readonly string? _imagePath;
    private bool _thumbRequested;
    private Bitmap? _thumb;

    public ProductItem(Product product, int compatibleCount, string? imagePath, IReadOnlyList<HighlightSpan>? highlights = null)
    {
        Product = product;
        CompatibleCount = compatibleCount;
        _imagePath = imagePath;
        Highlights = highlights ?? [];
    }

    public string Id => Product.Id;
    public string Name => Product.Name;
    public string Brand => Product.Brand;
    public string Category => Product.Category.ToRussian();
    public ProductCategory CategoryValue => Product.Category;
    public bool IsDevice => Product.IsDevice;
    public string Resistance => Fmt.Resistance(Product);
    public string Capacity => Fmt.Capacity(Product);
    public string Power => Fmt.Power(Product);
    public bool HasResistance => Resistance != "—";
    public bool HasCapacity => Capacity != "—";
    public bool HasPower => Power != "—";
    public string Battery => Product.BatteryMah is { } b ? $"{b} мА·ч" : "—";
    public string ShortSpecs => Fmt.ShortSpecs(Product);
    public string Platform => Product.Platform;
    public int CompatibleCount { get; }
    public string CompatibleText => CompatibleCount == 0
        ? "Нет подтверждённой совместимости"
        : Product.IsDevice
            ? $"{CompatibleCount} {Fmt.Plural(CompatibleCount, "совместимый расходник", "совместимых расходника", "совместимых расходников")}"
            : $"{CompatibleCount} {Fmt.Plural(CompatibleCount, "совместимое устройство", "совместимых устройства", "совместимых устройств")}";
    public bool IsVape => Product.IsVape;
    public bool HasLocation => Product.HasLocation;
    public string Location => Product.LocationText;
    public string Zone => Product.Zone;
    public string Shelf => Product.Shelf;
    /// <summary>Вторая строка в подсказках поиска.</summary>
    public string SuggestLine => Product.IsVape
        ? $"{Category} · {Resistance} · {CompatibleText}" + (HasLocation ? $" · {Product.Zone}" : "")
        : $"{Category}" + (HasLocation ? $" · {Location}" : "") + (HasPrice ? $" · {RetailPrice}" : "");
    public string CompatibleCardText => !Product.IsVape ? (HasLocation ? (Product.Shelf.Length > 0 ? Product.Shelf : Product.Zone) : "Место не указано")
        : CompatibleCount == 0 ? "Нет данных о совместимости"
        : Product.IsDevice ? $"{CompatibleCount} {Fmt.Plural(CompatibleCount, "расходник", "расходника", "расходников")}"
        : $"Подходит к {CompatibleCount} {Fmt.Plural(CompatibleCount, "устройству", "устройствам", "устройствам")}";
    public string CompatibleShort => CompatibleCount.ToString();
    public bool InStock => Product.InStock;
    public int Quantity => Product.Quantity;
    public string StockText => Product.InStock ? (Product.Quantity > 0 ? $"В наличии · {Product.Quantity} шт." : "В наличии") : "Нет в наличии";
    public string StockShort => Product.InStock ? (Product.Quantity > 0 ? $"{Product.Quantity} шт." : "Есть") : "Нет";
    public string RetailPrice => Fmt.Money(Product.RetailPrice);
    public bool HasPrice => Product.RetailPrice is not null;
    public bool IsFavorite => Product.IsFavorite;
    public bool HasImage => _imagePath != null;
    public string Monogram => string.IsNullOrEmpty(Product.Brand) ? "?" : Product.Brand[..1].ToUpperInvariant();
    public IReadOnlyList<HighlightSpan> Highlights { get; }

    /// <summary>Миниатюра (≈ 360 px), загружается в фоне при первом обращении.</summary>
    public Bitmap? Thumb
    {
        get
        {
            if (!_thumbRequested && _imagePath != null)
            {
                _thumbRequested = true;
                _ = LoadThumbAsync();
            }
            return _thumb;
        }
    }

    private async Task LoadThumbAsync()
    {
        var bmp = await ImageCache.GetAsync(_imagePath, 360);
        if (bmp is null) return;
        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
        {
            _thumb = bmp;
            OnPropertyChanged(nameof(Thumb));
            OnPropertyChanged(nameof(CardImage));
        });
    }

    public Bitmap? LargeImage => ImageCache.Get(_imagePath, 900);

    /// <summary>Путь к фото полки (если указано).</summary>
    public string? ShelfPhotoPath { get; init; }
    public bool HasShelfPhoto => ShelfPhotoPath != null;
    private Bitmap? _shelfThumb;
    private bool _shelfRequested;
    /// <summary>Миниатюра фото полки — для карточек без фото товара.</summary>
    public Bitmap? ShelfThumb
    {
        get
        {
            if (!_shelfRequested && ShelfPhotoPath != null)
            {
                _shelfRequested = true;
                _ = Task.Run(async () =>
                {
                    var b = ImageCache.Get(ShelfPhotoPath, 480);
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => { _shelfThumb = b; OnPropertyChanged(nameof(ShelfThumb)); OnPropertyChanged(nameof(CardImage)); });
                });
            }
            return _shelfThumb;
        }
    }
    /// <summary>Картинка карточки: фото товара, а если его нет — фото полки, где он стоит.</summary>
    public Bitmap? CardImage => HasImage ? Thumb : ShelfThumb;
    public bool CardHasImage => HasImage || HasShelfPhoto;
}
