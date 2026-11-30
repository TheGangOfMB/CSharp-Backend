using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.App.ViewModels;

/// <summary>Результаты умного поиска: лучшее совпадение + совместимые позиции + остальные результаты.</summary>
public sealed partial class SearchViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    public override string Title => "Поиск";
    public override string NavKey => "";
    public string Query { get; }

    [ObservableProperty] private ProductItem? _best;
    [ObservableProperty] private string _relatedTitle = "";
    [ObservableProperty] private string _summary = "";
    [ObservableProperty] private bool _hasBest;
    [ObservableProperty] private bool _hasRelated;
    [ObservableProperty] private bool _hasOthers;
    [ObservableProperty] private bool _isEmpty;
    public ObservableCollection<CompatItem> Related { get; } = [];
    public ObservableCollection<ProductItem> Others { get; } = [];

    public SearchViewModel(MainViewModel main, string query)
    {
        _main = main;
        Query = query;
        Load();
    }

    public override void OnCatalogChanged() => Load();

    private void Load()
    {
        var idx = _main.App.Catalog.Index;
        var r = idx.Search.SmartSearch(Query, p => idx.GetCompatible(p));
        Related.Clear();
        Others.Clear();
        Best = r.Best is null ? null : _main.MakeItem(r.Best.Product, r.Best.Highlights);
        HasBest = Best != null;
        if (r.Best != null)
        {
            foreach (var (p, l) in r.Related)
                Related.Add(new CompatItem { Item = _main.MakeItem(p), Level = l.Level, Note = l.Note, SourceUrl = l.SourceUrl });
            RelatedTitle = r.Best.Product.IsDevice ? "Совместимые расходники" : "Подходит к устройствам";
        }
        var relatedIds = Related.Select(x => x.Item.Id).ToHashSet();
        foreach (var h in r.Hits.Where(h => h.Product.Id != r.Best?.Product.Id))
            Others.Add(_main.MakeItem(h.Product, h.Highlights));
        HasRelated = Related.Count > 0;
        HasOthers = Others.Count > 0;
        IsEmpty = r.Hits.Count == 0;
        Summary = IsEmpty
            ? "Ничего не найдено. Попробуйте часть названия, модель или сопротивление, например «xros 0.8»"
            : $"Найдено {r.Hits.Count} {Fmt.Plural(r.Hits.Count, "товар", "товара", "товаров")}" +
              (r.CategoryIntent is { } c ? $" · категория: {c.ToRussianPlural().ToLowerInvariant()}" : "");
    }

    [RelayCommand] private void Open(ProductItem item) => _main.OpenProduct(item.Id);
    [RelayCommand] private void OpenRelated(CompatItem item) => _main.OpenProduct(item.Item.Id);
}
