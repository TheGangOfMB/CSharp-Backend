using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.App.ViewModels;

/// <summary>Управление каталогом: список товаров, редактор, импорт/экспорт, резервные копии.</summary>
public sealed partial class ManageViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    public override string Title => "Управление каталогом";
    public override string NavKey => "manage";

    public ObservableCollection<ProductItem> Items { get; } = [];
    [ObservableProperty] private string _query = "";
    [ObservableProperty] private int _categoryFilter = -1; // -1 все
    [ObservableProperty] private ProductItem? _selected;
    [ObservableProperty] private EditorViewModel? _editor;
    [ObservableProperty] private string _countText = "";
    [ObservableProperty] private string _stockValueText = "";
    private bool _quietSelect;

    private void SelectQuietly(ProductItem? item)
    {
        _quietSelect = true;
        Selected = item;
        _quietSelect = false;
    }

    public ManageViewModel(MainViewModel main, string? productId = null, ProductCategory? newCategory = null)
    {
        _main = main;
        Refresh();
        if (productId != null && main.App.Catalog.Index.Get(productId) is { } p)
        {
            Selected = Items.FirstOrDefault(i => i.Id == productId);
            if (Selected is null) Editor = new EditorViewModel(main, p, null, OnSaved);
        }
        else if (newCategory != null) New(((int)newCategory.Value).ToString());
    }

    public override void OnCatalogChanged() => Refresh();

    partial void OnQueryChanged(string value) => Refresh();
    partial void OnCategoryFilterChanged(int value) => Refresh();

    partial void OnSelectedChanged(ProductItem? value)
    {
        if (value is null || _quietSelect) return;
        var p = _main.App.Catalog.Index.Get(value.Id);
        if (p != null) Editor = new EditorViewModel(_main, p, null, OnSaved);
    }

    private void Refresh()
    {
        var idx = _main.App.Catalog.Index;
        var keep = Selected?.Id ?? Editor?.SavedId;
        IEnumerable<Product> q = idx.Products;
        if (CategoryFilter >= 0) q = q.Where(p => (int)p.Category == CategoryFilter);
        if (!string.IsNullOrWhiteSpace(Query))
        {
            var hits = idx.Search.Search(Query, 1000).Select(h => h.Product.Id).ToList();
            var order = hits.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
            q = q.Where(p => order.ContainsKey(p.Id)).OrderBy(p => order[p.Id]);
        }
        var list = q.ToList();
        Items.Clear();
        foreach (var p in list) Items.Add(_main.MakeItem(p));
        CountText = $"{list.Count} из {idx.Products.Count}";
        var stockValue = idx.Products.Where(p => p.InStock && p.RetailPrice != null).Sum(p => p.RetailPrice!.Value * Math.Max(p.Quantity, 0));
        var stockUnits = idx.Products.Where(p => p.InStock).Sum(p => p.Quantity);
        StockValueText = $"На складе: {stockUnits} шт. · в розничных ценах {Fmt.Money(stockValue)}";
        if (keep != null)
        {
            var sel = Items.FirstOrDefault(i => i.Id == keep);
            if (sel != null && !ReferenceEquals(sel, Selected))
            {
                SelectQuietly(sel); // выделяем без пересоздания редактора
            }
        }
    }

    private void OnSaved()
    {
        var id = Editor?.SavedId;
        if (id != null && _main.App.Catalog.Index.Get(id) is { } p)
        {
            SelectQuietly(Items.FirstOrDefault(i => i.Id == id));
            Editor = new EditorViewModel(_main, p, null, OnSaved);
        }
    }

    [RelayCommand]
    private void New(string category)
    {
        SelectQuietly(null);
        Editor = new EditorViewModel(_main, null, (ProductCategory)int.Parse(category), OnSaved);
    }

    [RelayCommand]
    private async Task DeleteSelected()
    {
        if (Editor is null || Editor.IsNew || Editor.SavedId is not { } id) return;
        var p = _main.App.Catalog.Index.Get(id);
        if (p is null) return;
        var links = _main.App.Catalog.Index.Links.Count(l => l.DeviceId == id || l.ConsumableId == id);
        if (!await _main.ConfirmAsync("Удалить товар?", $"«{p.Name}» будет удалён из каталога вместе с {links} {Fmt.Plural(links, "связью", "связями", "связями")} совместимости. Перед удалением можно создать резервную копию в этом разделе.", "Удалить", danger: true))
            return;
        _main.RunSafe(() =>
        {
            _main.App.Catalog.Delete(p);
            Editor = null;
            SelectQuietly(null);
            _main.Toast($"«{p.Name}» удалён");
        }, "Не удалось удалить товар");
    }

    [RelayCommand]
    private void OpenInCatalog()
    {
        if (Editor?.SavedId is { } id && !Editor.IsNew) _main.OpenProduct(id);
    }

    // ---------- импорт / экспорт / резервные копии ----------

    [RelayCommand]
    private async Task Import()
    {
        await _main.RunSafeAsync(async () =>
        {
            var path = await _main.App.PickOpenFileAsync("Импорт каталога", ("Каталог Tobacco Assistant", ["*.zip", "*.json"]));
            if (path is null) return;
            var replace = await _main.ConfirmAsync("Как импортировать?",
                "«Заменить» — удалит текущий каталог и загрузит файл целиком.\n«Отмена» в этом окне — добавит новые товары и обновит существующие (наличие и цены сохранятся у товаров, которых нет в файле).",
                "Заменить каталог", danger: true);
            _main.App.Catalog.CreateBackup(Path.Combine(_main.App.Paths.BackupsDir, $"before-import-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.zip"));
            var (n, l) = _main.App.Catalog.Import(path, replace);
            _main.Toast($"Импортировано: {n} товаров, {l} связей" + (replace ? " (каталог заменён)" : ""));
        }, "Импорт не выполнен");
    }

    [RelayCommand]
    private async Task ExportZip()
    {
        await _main.RunSafeAsync(async () =>
        {
            var path = await _main.App.PickSaveFileAsync("Экспорт каталога", $"catalog-{DateTime.Now:yyyy-MM-dd}.zip", "zip", "Архив каталога (с фото)");
            if (path is null) return;
            _main.App.Catalog.Export(path);
            _main.Toast("Каталог экспортирован вместе с фото");
        }, "Экспорт не выполнен");
    }

    [RelayCommand]
    private async Task ExportJson()
    {
        await _main.RunSafeAsync(async () =>
        {
            var path = await _main.App.PickSaveFileAsync("Экспорт данных", $"catalog-{DateTime.Now:yyyy-MM-dd}.json", "json", "JSON");
            if (path is null) return;
            _main.App.Catalog.Export(path);
            _main.Toast("Данные каталога экспортированы в JSON");
        }, "Экспорт не выполнен");
    }

    [RelayCommand]
    private async Task ExportCsv()
    {
        await _main.RunSafeAsync(async () =>
        {
            var path = await _main.App.PickSaveFileAsync("Остатки и цены (Excel)", $"остатки-{DateTime.Now:yyyy-MM-dd}.csv", "csv", "CSV для Excel");
            if (path is null) return;
            _main.App.Catalog.ExportCsv(path);
            _main.Toast("Остатки выгружены в CSV — откройте в Excel");
        }, "Экспорт не выполнен");
    }

    [RelayCommand]
    private async Task ImportStock()
    {
        await _main.RunSafeAsync(async () =>
        {
            var path = await _main.App.PickOpenFileAsync("Импорт остатков и цен", ("CSV (Excel)", ["*.csv", "*.txt"]));
            if (path is null) return;
            _main.App.Catalog.CreateBackup(Path.Combine(_main.App.Paths.BackupsDir, $"before-stock-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.zip"));
            var (n, notFound) = _main.App.Catalog.ImportStockCsv(path);
            _main.Toast($"Обновлено позиций: {n}" + (notFound.Count > 0 ? $". Не найдено в каталоге: {notFound.Count} ({string.Join(", ", notFound.Take(3))}{(notFound.Count > 3 ? "…" : "")})" : ""),
                notFound.Count > 0 ? "info" : "ok");
        }, "Импорт остатков не выполнен");
    }

    [RelayCommand]
    private void Backup()
    {
        _main.RunSafe(() =>
        {
            var path = _main.App.Catalog.CreateBackup();
            _main.Toast($"Резервная копия создана: {Path.GetFileName(path)}");
        }, "Резервная копия не создана");
    }

    [RelayCommand]
    private async Task Restore()
    {
        await _main.RunSafeAsync(async () =>
        {
            var path = await _main.App.PickOpenFileAsync("Восстановление из резервной копии", ("Резервная копия", ["*.zip"]));
            if (path is null) return;
            if (!await _main.ConfirmAsync("Восстановить базу?", "Текущий каталог будет заменён данными из резервной копии. Перед этим автоматически сохранится копия текущего состояния.", "Восстановить", danger: true))
                return;
            _main.App.Catalog.RestoreBackup(path);
            Editor = null;
            _main.Toast("База восстановлена из резервной копии");
        }, "Восстановление не выполнено");
    }

    [RelayCommand] private Task OpenBackups() => _main.App.OpenFolderAsync(_main.App.Paths.BackupsDir);
}
