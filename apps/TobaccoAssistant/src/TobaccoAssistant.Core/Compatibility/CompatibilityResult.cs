using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Core.Compatibility;

public enum ReasonKind { Info, Positive, Warning, Problem }

public sealed record CompatibilityReason(ReasonKind Kind, string Text);

/// <summary>Итог проверки пары «устройство — расходник» с объяснением.</summary>
public sealed class CompatibilityResult
{
    public CompatibilityLevel Level { get; init; }
    public string Title => Level.ToRussian();
    public string Headline { get; init; } = "";
    public IReadOnlyList<CompatibilityReason> Reasons { get; init; } = [];
    public IReadOnlyList<string> Sources { get; init; } = [];
    public Product? Device { get; init; }
    public Product? Consumable { get; init; }
}
