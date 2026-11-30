using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Core.Search;

/// <summary>Диапазон символов в названии товара, который нужно подсветить.</summary>
public readonly record struct HighlightSpan(int Start, int Length);

public sealed class SearchHit
{
    public required Product Product { get; init; }
    public double Score { get; init; }
    public IReadOnlyList<HighlightSpan> Highlights { get; init; } = [];
}

/// <summary>Результат «умного» поиска: найденные товары и связанные с лучшим совпадением.</summary>
public sealed class SmartSearchResult
{
    public string Query { get; init; } = "";
    public IReadOnlyList<SearchHit> Hits { get; init; } = [];
    /// <summary>Лучшее совпадение, если оно однозначное.</summary>
    public SearchHit? Best { get; init; }
    /// <summary>Для устройства — совместимые расходники, для расходника — совместимые устройства.</summary>
    public IReadOnlyList<(Product Product, CompatibilityLink Link)> Related { get; init; } = [];
    public ProductCategory? CategoryIntent { get; init; }
}
