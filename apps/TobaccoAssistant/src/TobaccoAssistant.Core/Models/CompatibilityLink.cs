namespace TobaccoAssistant.Core.Models;

/// <summary>
/// Явная запись о совместимости «устройство — расходник» с источником.
/// Записи с уровнем Confirmed/Limited/Incompatible/Unknown переопределяют автоматическую логику.
/// </summary>
public sealed class CompatibilityLink
{
    public string DeviceId { get; set; } = "";
    public string ConsumableId { get; set; } = "";
    public CompatibilityLevel Level { get; set; } = CompatibilityLevel.Confirmed;
    /// <summary>Пояснение (особенности совместимости), показывается продавцу.</summary>
    public string Note { get; set; } = "";
    /// <summary>Ссылка на источник, подтверждающий запись.</summary>
    public string SourceUrl { get; set; } = "";

    public CompatibilityLink Clone() => (CompatibilityLink)MemberwiseClone();
}
