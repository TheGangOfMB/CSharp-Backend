namespace TobaccoAssistant.Core.Models;

/// <summary>Уровень совместимости устройства и расходника.</summary>
public enum CompatibilityLevel
{
    /// <summary>Серый — недостаточно проверенных данных.</summary>
    Unknown = 0,
    /// <summary>Зелёный — совместимость подтверждена.</summary>
    Confirmed = 1,
    /// <summary>Жёлтый — совместимость ограничена.</summary>
    Limited = 2,
    /// <summary>Красный — несовместимы.</summary>
    Incompatible = 3,
}

public static class CompatibilityLevelExtensions
{
    public static string ToRussian(this CompatibilityLevel l) => l switch
    {
        CompatibilityLevel.Confirmed => "Совместимость подтверждена",
        CompatibilityLevel.Limited => "Совместимость ограничена",
        CompatibilityLevel.Incompatible => "Несовместимы",
        _ => "Недостаточно проверенных данных",
    };

    public static string ToShortRussian(this CompatibilityLevel l) => l switch
    {
        CompatibilityLevel.Confirmed => "Подтверждено",
        CompatibilityLevel.Limited => "Ограничено",
        CompatibilityLevel.Incompatible => "Несовместимо",
        _ => "Нет данных",
    };
}
