namespace TobaccoAssistant.Core.Models;

/// <summary>Товар каталога: устройство, картридж или испаритель.</summary>
public sealed class Product
{
    /// <summary>Стабильный идентификатор (slug), например «vaporesso-xros-6».</summary>
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public ProductCategory Category { get; set; }

    /// <summary>
    /// Система посадки / платформа расходников: «XROS», «VMATE», «Geekvape B» и т.д.
    /// У устройства — какие расходники оно принимает, у расходника — к какой системе он относится.
    /// </summary>
    public string Platform { get; set; } = "";

    /// <summary>Дополнительные варианты названия для поиска (русские, сокращения), через «;».</summary>
    public string Aliases { get; set; } = "";

    /// <summary>Штрихкоды (EAN/UPC), по одному на строку. Один товар может иметь несколько (упаковка, цвет).</summary>
    public string Barcodes { get; set; } = "";

    /// <summary>Где лежит: зона магазина («Шкаф 3», «Витрина-прилавок»).</summary>
    public string Zone { get; set; } = "";
    /// <summary>Где лежит: место в зоне («4-я полка сверху»).</summary>
    public string Shelf { get; set; } = "";
    /// <summary>Фото полки/шкафа (файл в папке images).</summary>
    public string ShelfPhoto { get; set; } = "";

    /// <summary>Сопротивление расходника, Ом.</summary>
    public double? ResistanceOhm { get; set; }
    /// <summary>Допустимое сопротивление устройства: минимум, Ом.</summary>
    public double? ResistanceMinOhm { get; set; }
    /// <summary>Допустимое сопротивление устройства: максимум, Ом.</summary>
    public double? ResistanceMaxOhm { get; set; }
    /// <summary>Текстовое описание сопротивления, если одно число не описывает товар («0,4 / 0,7 / 1,0 Ом, переключаемое»).</summary>
    public string ResistanceText { get; set; } = "";

    /// <summary>Расходник: рекомендуемая мощность (от). Устройство: выходная мощность (от).</summary>
    public double? PowerMinW { get; set; }
    /// <summary>Расходник: рекомендуемая мощность (до). Устройство: максимальная выходная мощность.</summary>
    public double? PowerMaxW { get; set; }

    /// <summary>Объём, мл (картридж/под устройства).</summary>
    public double? CapacityMl { get; set; }
    /// <summary>Текст объёма, если есть варианты («3 мл / 2 мл TPD»).</summary>
    public string CapacityText { get; set; } = "";

    public int? BatteryMah { get; set; }
    public string FillType { get; set; } = "";
    public string CoilType { get; set; } = "";
    /// <summary>Количество в упаковке.</summary>
    public int? PackQty { get; set; }

    /// <summary>Краткое описание (1–2 предложения).</summary>
    public string Summary { get; set; } = "";
    /// <summary>Особенности конструкции, по одной на строку.</summary>
    public string Features { get; set; } = "";
    /// <summary>Важные ограничения совместимости.</summary>
    public string Limitations { get; set; } = "";
    /// <summary>Заметки продавца.</summary>
    public string Notes { get; set; } = "";

    /// <summary>Имя файла изображения в папке images.</summary>
    public string ImageFile { get; set; } = "";
    /// <summary>Откуда взято изображение.</summary>
    public string ImageSource { get; set; } = "";

    /// <summary>Источники характеристик, по одному URL на строку.</summary>
    public string SourceUrls { get; set; } = "";
    /// <summary>Дата проверки информации (yyyy-MM-dd).</summary>
    public string VerifiedOn { get; set; } = "";
    /// <summary>Тип источника: official — сайт производителя, retailer — данные продавцов, mixed.</summary>
    public string SourceKind { get; set; } = "official";

    // --- Ассортимент магазина ---
    public bool InStock { get; set; }
    public int Quantity { get; set; }
    public decimal? PurchasePrice { get; set; }
    public decimal? RetailPrice { get; set; }
    public bool IsFavorite { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public bool IsDevice => Category == ProductCategory.Device;
    public bool IsVape => Category.IsVape();
    public bool HasLocation => Zone.Length > 0 || Shelf.Length > 0;
    public string LocationText => Zone.Length > 0 && Shelf.Length > 0 ? $"{Zone} · {Shelf}" : Zone + Shelf;
    public bool IsConsumable => Category.IsConsumable();

    public IEnumerable<string> SourceList =>
        SourceUrls.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public IEnumerable<string> BarcodeList =>
        Barcodes.Split(['\n', ';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public IEnumerable<string> FeatureList =>
        Features.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public Product Clone() => (Product)MemberwiseClone();
}
