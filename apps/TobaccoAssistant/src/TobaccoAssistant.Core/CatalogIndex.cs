using TobaccoAssistant.Core.Compatibility;
using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Core.Search;

namespace TobaccoAssistant.Core;

/// <summary>
/// Каталог в памяти: товары, связи совместимости, поиск. Неизменяемый снимок —
/// при изменении базы создаётся новый экземпляр (дёшево на сотнях позиций, безопасно для UI-потока).
/// </summary>
public sealed class CatalogIndex
{
    private readonly Dictionary<string, Product> _byId;
    private readonly Dictionary<(string, string), CompatibilityLink> _links;
    private readonly Dictionary<string, List<CompatibilityLink>> _byDevice;
    private readonly Dictionary<string, List<CompatibilityLink>> _byConsumable;
    private readonly Dictionary<string, Product> _byBarcode = new(StringComparer.Ordinal);

    public IReadOnlyList<Product> Products { get; }
    public IReadOnlyList<CompatibilityLink> Links { get; }
    public SearchEngine Search { get; }

    public CatalogIndex(IEnumerable<Product> products, IEnumerable<CompatibilityLink> links)
    {
        Products = products.OrderBy(p => p.Brand, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Category).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        _byId = Products.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);
        Links = links.Where(l => _byId.ContainsKey(l.DeviceId) && _byId.ContainsKey(l.ConsumableId)).ToList();
        _links = new();
        _byDevice = new(StringComparer.OrdinalIgnoreCase);
        _byConsumable = new(StringComparer.OrdinalIgnoreCase);
        foreach (var l in Links)
        {
            _links[(l.DeviceId.ToLowerInvariant(), l.ConsumableId.ToLowerInvariant())] = l;
            (_byDevice.TryGetValue(l.DeviceId, out var d) ? d : _byDevice[l.DeviceId] = []).Add(l);
            (_byConsumable.TryGetValue(l.ConsumableId, out var c) ? c : _byConsumable[l.ConsumableId] = []).Add(l);
        }
        foreach (var p in Products)
            foreach (var code in p.BarcodeList)
            {
                var n = Barcode.Normalize(code);
                if (n.Length > 0) _byBarcode.TryAdd(n, p);
            }
        Search = new SearchEngine(Products);
    }

    /// <summary>Поиск товара по отсканированному штрихкоду.</summary>
    public Product? FindByBarcode(string? code)
    {
        foreach (var v in Barcode.Variants(Barcode.Normalize(code)))
            if (_byBarcode.TryGetValue(v, out var p)) return p;
        // код маркировки «Честный знак»: ищем по GTIN внутри
        if (Barcode.ExtractGtin(code) is { } gtin)
            foreach (var v in Barcode.Variants(gtin))
                if (_byBarcode.TryGetValue(v, out var p)) return p;
        return null;
    }

    public Product? Get(string? id) => id != null && _byId.TryGetValue(id, out var p) ? p : null;

    public CompatibilityLink? GetLink(string deviceId, string consumableId)
        => _links.TryGetValue((deviceId.ToLowerInvariant(), consumableId.ToLowerInvariant()), out var l) ? l : null;

    public CompatibilityResult Check(Product a, Product b)
    {
        var device = a.IsDevice ? a : b;
        var consumable = a.IsDevice ? b : a;
        return CompatibilityEngine.Check(a, b, GetLink(device.Id, consumable.Id));
    }

    /// <summary>
    /// Совместимые товары с итоговым уровнем (с учётом технических проверок).
    /// Для устройства — расходники, для расходника — устройства. Несовместимые и «нет данных» не включаются.
    /// </summary>
    public IReadOnlyList<(Product Product, CompatibilityLink Link)> GetCompatible(Product p, bool includeUnknown = false)
    {
        var list = p.IsDevice
            ? (_byDevice.TryGetValue(p.Id, out var d) ? d : [])
            : (_byConsumable.TryGetValue(p.Id, out var c) ? c : []);
        var result = new List<(Product, CompatibilityLink)>();
        foreach (var l in list)
        {
            var other = Get(p.IsDevice ? l.ConsumableId : l.DeviceId);
            if (other is null) continue;
            var effective = CompatibilityEngine.Check(p, other, l).Level;
            if (effective == CompatibilityLevel.Incompatible) continue;
            if (effective == CompatibilityLevel.Unknown && !includeUnknown) continue;
            var shown = l.Clone();
            shown.Level = effective;
            result.Add((other, shown));
        }
        return result
            .OrderBy(x => x.Item2.Level == CompatibilityLevel.Confirmed ? 0 : x.Item2.Level == CompatibilityLevel.Limited ? 1 : 2)
            .ThenBy(x => x.Item1.Brand).ThenBy(x => x.Item1.Category).ThenBy(x => x.Item1.ResistanceOhm ?? 0).ThenBy(x => x.Item1.Name)
            .ToList();
    }

    public int CountCompatible(Product p) => GetCompatible(p).Count;

    public IReadOnlyList<string> Brands => Products.Select(p => p.Brand).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(b => b).ToList();
}
