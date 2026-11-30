using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.App.Services;
using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.App.ViewModels;

public sealed record NavItem(string Key, string Title, string Icon, bool IsSeparatorBefore = false)
{
    public Geometry? Geometry => Application.Current?.TryGetResource(Icon, null, out var g) == true ? g as Geometry : null;
}

public sealed partial class ToastItem : ObservableObject
{
    public required string Message { get; init; }
    public required string Kind { get; init; } // ok | error | info
    public bool IsError => Kind == "error";
    public bool IsOk => Kind == "ok";
}

/// <summary>Главная модель окна: навигация, глобальный поиск, уведомления, диалоги подтверждения.</summary>
public sealed partial class MainViewModel : ViewModelBase
{
    private readonly AppServices _app;
    private readonly Stack<PageViewModel> _back = new();
    private bool _suppressNav;

    public IReadOnlyList<NavItem> NavItems { get; } =
    [
        new("home", "Главная", "IconHome"),
        new("all", "Все товары", "IconGrid"),
        new("devices", "POD-системы", "IconDevice"),
        new("cartridges", "Картриджи", "IconCartridge"),
        new("coils", "Испарители", "IconCoil"),
        new("shop", "Табак и одноразки", "IconBox"),
        new("map", "Где лежит", "IconMapPin"),
        new("compat", "Проверка совместимости", "IconLink"),
        new("brands", "Бренды", "IconTag"),
        new("favorites", "Избранное", "IconStar"),
        new("manage", "Управление каталогом", "IconDatabase"),
        new("settings", "Настройки", "IconSliders"),
    ];

    [ObservableProperty] private PageViewModel _currentPage = null!;
    [ObservableProperty] private NavItem? _selectedNav;
    [ObservableProperty] private bool _canGoBack;
    [ObservableProperty] private bool _sidebarCollapsed;
    [ObservableProperty] private bool _isDark = true;

    // --- поиск ---
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private bool _isSuggestOpen;
    [ObservableProperty] private ProductItem? _selectedSuggestion;
    public ObservableCollection<ProductItem> Suggestions { get; } = [];
    [ObservableProperty] private string _suggestFooter = "";

    // --- уведомления и диалог ---
    public ObservableCollection<ToastItem> Toasts { get; } = [];
    [ObservableProperty] private bool _isDialogOpen;
    [ObservableProperty] private string _dialogTitle = "";
    [ObservableProperty] private string _dialogText = "";
    [ObservableProperty] private string _dialogConfirm = "Да";
    [ObservableProperty] private bool _dialogDanger;
    private TaskCompletionSource<bool>? _dialogTcs;

    public int ProductCount => _app.Catalog.Index.Products.Count;
    public int InStockCount => _app.Catalog.Index.Products.Count(p => p.InStock);

    public MainViewModel(AppServices app)
    {
        _app = app;
        SidebarCollapsed = app.Settings.Current.SidebarCollapsed;
        _app.Catalog.Changed += OnCatalogChanged;
        ApplyTheme(app.Settings.Current.Theme);
        Navigate("home");
    }

    public AppServices App => _app;

    private void OnCatalogChanged()
    {
        CurrentPage?.OnCatalogChanged();
        foreach (var p in _back) p.OnCatalogChanged();
        OnPropertyChanged(nameof(ProductCount));
        OnPropertyChanged(nameof(InStockCount));
        if (!string.IsNullOrWhiteSpace(SearchText)) UpdateSuggestions();
    }

    // ================= навигация =================

    partial void OnSelectedNavChanged(NavItem? value)
    {
        if (_suppressNav || value is null) return;
        Navigate(value.Key);
    }

    public void Navigate(string key)
    {
        PageViewModel page = key switch
        {
            "home" => new HomeViewModel(this),
            "all" => new CatalogViewModel(this, CatalogMode.All),
            "devices" => new CatalogViewModel(this, CatalogMode.Devices),
            "cartridges" => new CatalogViewModel(this, CatalogMode.Cartridges),
            "coils" => new CatalogViewModel(this, CatalogMode.Coils),
            "favorites" => new CatalogViewModel(this, CatalogMode.Favorites),
            "shop" => new CatalogViewModel(this, CatalogMode.Shop),
            "map" => new StoreMapViewModel(this),
            "compat" => new CompatibilityViewModel(this),
            "brands" => new BrandsViewModel(this),
            "manage" => new ManageViewModel(this),
            "settings" => new SettingsViewModel(this),
            _ => new HomeViewModel(this),
        };
        Show(page, clearHistory: true);
    }

    private void Show(PageViewModel page, bool clearHistory)
    {
        if (clearHistory) _back.Clear();
        else if (CurrentPage != null) _back.Push(CurrentPage);
        CurrentPage = page;
        page.OnNavigatedTo();
        CanGoBack = _back.Count > 0;
        _suppressNav = true;
        SelectedNav = NavItems.FirstOrDefault(n => n.Key == page.NavKey);
        _suppressNav = false;
        IsSuggestOpen = false;
    }

    [RelayCommand]
    private void GoBack()
    {
        if (_back.Count == 0) return;
        CurrentPage = _back.Pop();
        CurrentPage.OnNavigatedTo();
        CanGoBack = _back.Count > 0;
        _suppressNav = true;
        SelectedNav = NavItems.FirstOrDefault(n => n.Key == CurrentPage.NavKey);
        _suppressNav = false;
    }

    public void OpenProduct(string id)
    {
        var p = _app.Catalog.Index.Get(id);
        if (p is null) { Toast("Товар не найден — возможно, он был удалён", "error"); return; }
        _app.Settings.PushRecent(id);
        Show(new ProductViewModel(this, id), clearHistory: false);
    }

    [RelayCommand] private void OpenItem(ProductItem? item) { if (item != null) OpenProduct(item.Id); }
    [RelayCommand] private void OpenCompatItem(CompatItem? item) { if (item != null) OpenProduct(item.Item.Id); }

    [ObservableProperty] private string _lastScan = "";
    [ObservableProperty] private string _lastScanLocation = "";

    /// <summary>Скан пришёл, пока активна другая программа: показать окошко поверх неё.</summary>
    public event Action<ScanPopupViewModel>? BackgroundScan;
    /// <summary>Просьба вывести окно справочника на передний план.</summary>
    public event Action? ActivateRequested;

    /// <summary>Скан из фонового хука. activeWindow — активно ли окно справочника.</summary>
    public void OnGlobalScan(string rawCode, bool activeWindow)
    {
        if (activeWindow) { HandleScan(rawCode); return; }
        var code = Core.Barcode.FromScan(rawCode);
        if (code.Length == 0) return;
        LastScan = code;
        var idx = _app.Catalog.Index;
        var p = idx.FindByBarcode(code);
        ProductItem? item = p is null ? null : MakeItem(p);
        var related = p is null ? [] : idx.GetCompatible(p).Take(4).Select(x => MakeItem(x.Product)).ToList();
        var title = p is null ? "" : p.IsDevice ? "ПОДХОДЯТ РАСХОДНИКИ" : "ПОДХОДИТ К УСТРОЙСТВАМ";
        BackgroundScan?.Invoke(new ScanPopupViewModel(this, code, item, related, title));
        LastScanLocation = p?.LocationText ?? "";
    }

    /// <summary>Клик по окошку скана: открыть справочник на этом товаре (или на привязке кода).</summary>
    public void OpenFromScan(string code)
    {
        ActivateRequested?.Invoke();
        HandleScan(code);
    }

    /// <summary>Сканер штрихкодов прислал код: открываем товар или предлагаем привязать код.</summary>
    public void HandleScan(string rawCode)
    {
        var code = Core.Barcode.FromScan(rawCode);
        if (code.Length == 0) return;
        LastScan = code;
        IsSuggestOpen = false;
        var p = _app.Catalog.Index.FindByBarcode(code);
        if (p != null)
        {
            SearchText = "";
            IsSuggestOpen = false;
            OpenProduct(p.Id);
            Toast($"Штрихкод {code}: {p.Name} — {(p.InStock ? (p.Quantity > 0 ? $"в наличии, {p.Quantity} шт." : "в наличии") : "нет в наличии")}" + (p.HasLocation ? $". Где: {p.LocationText}" : ""));
        }
        else
        {
            Show(new BarcodeAssignViewModel(this, code), clearHistory: false);
        }
    }

    public void OpenBrand(string brand) => Show(new CatalogViewModel(this, CatalogMode.All, brand), clearHistory: false);

    public void OpenCompat(string? deviceId = null, string? consumableId = null)
        => Show(new CompatibilityViewModel(this, deviceId, consumableId), clearHistory: false);

    public void OpenEditor(string? productId, ProductCategory? newCategory = null)
        => Show(new ManageViewModel(this, productId, newCategory), clearHistory: false);

    public void OpenSearch(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return;
        Show(new SearchViewModel(this, query), clearHistory: CurrentPage is SearchViewModel ? false : false);
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        SidebarCollapsed = !SidebarCollapsed;
        _app.Settings.Current.SidebarCollapsed = SidebarCollapsed;
        _app.Settings.Save();
    }

    // ================= поиск =================

    partial void OnSearchTextChanged(string value) => UpdateSuggestions();

    private void UpdateSuggestions()
    {
        Suggestions.Clear();
        if (string.IsNullOrWhiteSpace(SearchText)) { IsSuggestOpen = false; return; }
        var idx = _app.Catalog.Index;
        var hits = idx.Search.Search(SearchText, 60).ToList();
        if (Core.Barcode.LooksLikeBarcode(SearchText) && idx.FindByBarcode(SearchText) is { } byCode)
        {
            hits.RemoveAll(h => h.Product.Id == byCode.Id);
            hits.Insert(0, new Core.Search.SearchHit { Product = byCode, Score = 1000 });
        }
        foreach (var h in hits.Take(8))
            Suggestions.Add(MakeItem(h.Product, h.Highlights));
        SuggestFooter = hits.Count == 0
            ? "Ничего не найдено. Проверьте написание или попробуйте часть названия"
            : $"Найдено: {hits.Count}. Enter — все результаты и совместимость";
        IsSuggestOpen = true;
    }

    [RelayCommand]
    private void SubmitSearch()
    {
        if (SelectedSuggestion is { } s) { ChooseSuggestion(s); return; }
        if (string.IsNullOrWhiteSpace(SearchText)) return;
        if (Core.Barcode.LooksLikeBarcode(SearchText)) { var code = SearchText; SearchText = ""; HandleScan(code); return; }
        IsSuggestOpen = false;
        OpenSearch(SearchText.Trim());
    }

    [RelayCommand]
    private void ChooseSuggestion(ProductItem? item)
    {
        if (item is null) return;
        IsSuggestOpen = false;
        SelectedSuggestion = null;
        OpenProduct(item.Id);
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = "";
        IsSuggestOpen = false;
    }

    public void MoveSuggestion(int delta)
    {
        if (Suggestions.Count == 0) return;
        if (!IsSuggestOpen) IsSuggestOpen = true;
        var i = SelectedSuggestion is null ? -1 : Suggestions.IndexOf(SelectedSuggestion);
        i = Math.Clamp(i + delta, -1, Suggestions.Count - 1);
        SelectedSuggestion = i < 0 ? null : Suggestions[i];
    }

    // ================= тема =================

    [RelayCommand]
    private void ToggleTheme()
    {
        var next = IsDark ? "light" : "dark";
        ApplyTheme(next);
        _app.Settings.Current.Theme = next;
        _app.Settings.Save();
    }

    public void ApplyTheme(string theme)
    {
        if (Application.Current is not { } a) return;
        a.RequestedThemeVariant = theme switch
        {
            "light" => ThemeVariant.Light,
            "system" => ThemeVariant.Default,
            _ => ThemeVariant.Dark,
        };
        IsDark = a.ActualThemeVariant == ThemeVariant.Dark;
    }

    // ================= уведомления =================

    public void Toast(string message, string kind = "ok")
    {
        var t = new ToastItem { Message = message, Kind = kind };
        Toasts.Add(t);
        if (Toasts.Count > 4) Toasts.RemoveAt(0);
        _ = Task.Delay(kind == "error" ? 6000 : 3200).ContinueWith(_ =>
            Avalonia.Threading.Dispatcher.UIThread.Post(() => Toasts.Remove(t)));
    }

    [RelayCommand]
    private void DismissToast(ToastItem t) => Toasts.Remove(t);

    /// <summary>Диалог подтверждения внутри окна.</summary>
    public Task<bool> ConfirmAsync(string title, string text, string confirm = "Подтвердить", bool danger = false)
    {
        _dialogTcs?.TrySetResult(false);
        DialogTitle = title;
        DialogText = text;
        DialogConfirm = confirm;
        DialogDanger = danger;
        IsDialogOpen = true;
        _dialogTcs = new TaskCompletionSource<bool>();
        return _dialogTcs.Task;
    }

    [RelayCommand]
    private void DialogResult(string ok)
    {
        IsDialogOpen = false;
        _dialogTcs?.TrySetResult(ok == "1");
        _dialogTcs = null;
    }

    /// <summary>Безопасное выполнение действия: ошибка попадает в журнал и показывается уведомлением.</summary>
    public async Task RunSafeAsync(Func<Task> action, string errorPrefix)
    {
        try { await action(); }
        catch (Exception ex)
        {
            Log.Error(errorPrefix, ex);
            Toast($"{errorPrefix}: {ex.Message}", "error");
        }
    }

    public void RunSafe(Action action, string errorPrefix)
    {
        try { action(); }
        catch (Exception ex)
        {
            Log.Error(errorPrefix, ex);
            Toast($"{errorPrefix}: {ex.Message}", "error");
        }
    }

    public ProductItem MakeItem(Product p, IReadOnlyList<Core.Search.HighlightSpan>? hl = null)
        => new(p, _app.Catalog.Index.CountCompatible(p), _app.Catalog.ImagePath(p), hl) { ShelfPhotoPath = _app.Catalog.ShelfPhotoPath(p) };

    // ---------- просмотр фото (полки) на весь экран ----------
    [ObservableProperty] private Avalonia.Media.Imaging.Bitmap? _viewerImage;
    [ObservableProperty] private bool _isViewerOpen;
    [ObservableProperty] private string _viewerCaption = "";

    public void OpenPhoto(string? path, string caption)
    {
        if (path is null) return;
        ViewerImage = Services.ImageCache.Get(path, 1600);
        ViewerCaption = caption;
        IsViewerOpen = ViewerImage != null;
    }

    [RelayCommand] private void CloseViewer() => IsViewerOpen = false;
}
