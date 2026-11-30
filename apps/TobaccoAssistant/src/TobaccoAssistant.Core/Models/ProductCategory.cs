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
}

public static class ProductCategoryExtensions
{
    public static bool IsConsumable(this ProductCategory c) => c is ProductCategory.Cartridge or ProductCategory.Coil;

    public static string ToRussian(this ProductCategory c) => c switch
    {
        ProductCategory.Device => "POD-система",
        ProductCategory.Cartridge => "Картридж",
        ProductCategory.Coil => "Испаритель",
        _ => c.ToString(),
    };

    public static string ToRussianPlural(this ProductCategory c) => c switch
    {
        ProductCategory.Device => "POD-системы",
        ProductCategory.Cartridge => "Картриджи",
        ProductCategory.Coil => "Испарители",
        _ => c.ToString(),
    };
}
