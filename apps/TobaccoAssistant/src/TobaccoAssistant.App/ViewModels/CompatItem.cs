using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.App.ViewModels;

/// <summary>Связанный товар с уровнем совместимости и пояснением.</summary>
public sealed class CompatItem
{
    public required ProductItem Item { get; init; }
    public required CompatibilityLevel Level { get; init; }
    public string Note { get; init; } = "";
    public string SourceUrl { get; init; } = "";
    public string LevelText => Level.ToShortRussian();
    public bool IsConfirmed => Level == CompatibilityLevel.Confirmed;
    public bool IsLimited => Level == CompatibilityLevel.Limited;
    public bool IsUnknown => Level == CompatibilityLevel.Unknown;
    public bool IsIncompatible => Level == CompatibilityLevel.Incompatible;
    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
}
