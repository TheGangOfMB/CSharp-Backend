namespace TobaccoAssistant.Core.Models;

/// <summary>Категория товара в каталоге.</summary>
public enum ProductCategory
{
    /// <summary>POD-система / устройство.</summary>
    Device = 0,
    /// <summary>Картридж (под) — сменный резервуар, часто со встроенным испарителем.</summary>
    Cartridge = 1,
    /// <summary>Сменный испаритель (койл).</summary>
    Coil = 2,
    /// <summary>Сигареты и папиросы.</summary>
    Cigarettes = 3,
    /// <summary>Стики для систем нагревания (glo, IQOS/lil) и сами системы нагревания.</summary>
    HeatSticks = 4,
    /// <summary>Одноразовые электронные сигареты.</summary>
    Disposable = 5,
    /// <summary>Жидкости для заправки.</summary>
    Liquid = 6,
    /// <summary>Никотиновые паучи (снюс).</summary>
    Pouches = 7,
    /// <summary>Табак и смеси для кальяна.</summary>
    Hookah = 8,
    /// <summary>Сигариллы и сигары.</summary>
    Cigarillos = 9,
    /// <summary>Прочее (зажигалки, жевательная резинка и т.п.).</summary>
    Other = 10,
}

public static class ProductCategoryExtensions
{
    public static bool IsConsumable(this ProductCategory c) => c is ProductCategory.Cartridge or ProductCategory.Coil;
    /// <summary>Товары POD-раздела (участвуют в проверке совместимости).</summary>
    public static bool IsVape(this ProductCategory c) => c is ProductCategory.Device or ProductCategory.Cartridge or ProductCategory.Coil;

    public static readonly ProductCategory[] All = Enum.GetValues<ProductCategory>();

    public static string ToRussian(this ProductCategory c) => c switch
    {
        ProductCategory.Device => "POD-система",
        ProductCategory.Cartridge => "Картридж",
        ProductCategory.Coil => "Испаритель",
        ProductCategory.Cigarettes => "Сигареты",
        ProductCategory.HeatSticks => "Стики / нагревание",
        ProductCategory.Disposable => "Одноразка",
        ProductCategory.Liquid => "Жидкость",
        ProductCategory.Pouches => "Паучи (снюс)",
        ProductCategory.Hookah => "Для кальяна",
        ProductCategory.Cigarillos => "Сигариллы",
        _ => "Прочее",
    };

    public static string ToRussianPlural(this ProductCategory c) => c switch
    {
        ProductCategory.Device => "POD-системы",
        ProductCategory.Cartridge => "Картриджи",
        ProductCategory.Coil => "Испарители",
        ProductCategory.Cigarettes => "Сигареты и папиросы",
        ProductCategory.HeatSticks => "Стики и нагревание",
        ProductCategory.Disposable => "Одноразки",
        ProductCategory.Liquid => "Жидкости",
        ProductCategory.Pouches => "Паучи (снюс)",
        ProductCategory.Hookah => "Для кальяна",
        ProductCategory.Cigarillos => "Сигариллы",
        _ => "Прочее",
    };
}
