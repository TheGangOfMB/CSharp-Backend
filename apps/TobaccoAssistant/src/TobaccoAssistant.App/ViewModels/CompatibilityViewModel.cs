using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TobaccoAssistant.Core.Compatibility;
using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.App.ViewModels;

public sealed record ReasonItem(string Text, ReasonKind Kind)
{
    public bool IsPositive => Kind == ReasonKind.Positive;
    public bool IsWarning => Kind == ReasonKind.Warning;
    public bool IsProblem => Kind == ReasonKind.Problem;
    public bool IsInfo => Kind == ReasonKind.Info;
}

/// <summary>Инструмент проверки совместимости «устройство + расходник».</summary>
public sealed partial class CompatibilityViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    public override string Title => "Проверка совместимости";
    public override string NavKey => "compat";

    [ObservableProperty] private string _deviceQuery = "";
    [ObservableProperty] private string _consumableQuery = "";
    [ObservableProperty] private ProductItem? _device;
    [ObservableProperty] private ProductItem? _consumable;
    [ObservableProperty] private bool _deviceListOpen;
    [ObservableProperty] private bool _consumableListOpen;
    public ObservableCollection<ProductItem> DeviceMatches { get; } = [];
    public ObservableCollection<ProductItem> ConsumableMatches { get; } = [];
    public ObservableCollection<ReasonItem> Reasons { get; } = [];
    public ObservableCollection<string> ResultSources { get; } = [];
    public ObservableCollection<CompatItem> Suggestions { get; } = [];

    [ObservableProperty] private bool _hasResult;
    [ObservableProperty] private CompatibilityLevel _level;
    [ObservableProperty] private string _levelTitle = "";
    [ObservableProperty] private string _headline = "";
    [ObservableProperty] private string _suggestionsTitle = "";
    [ObservableProperty] private bool _hasSuggestions;

    public bool IsConfirmed => Level == CompatibilityLevel.Confirmed;
    public bool IsLimited => Level == CompatibilityLevel.Limited;
    public bool IsIncompatible => Level == CompatibilityLevel.Incompatible;
    public bool IsUnknown => Level == CompatibilityLevel.Unknown;

    private bool _picking;

    public CompatibilityViewModel(MainViewModel main, string? deviceId = null, string? consumableId = null)
    {
        _main = main;
        var s = main.App.Settings.Current;
        deviceId ??= consumableId is null ? s.LastCompatDeviceId : null;
        consumableId ??= deviceId is null || deviceId == s.LastCompatDeviceId ? s.LastCompatConsumableId : null;
        var idx = main.App.Catalog.Index;
        if (idx.Get(deviceId) is { IsDevice: true } d) SetDevice(_main.MakeItem(d));
        if (idx.Get(consumableId) is { IsConsumable: true } c) SetConsumable(_main.MakeItem(c));
        Recalculate();
    }

    public override void OnCatalogChanged()
    {
        var idx = _main.App.Catalog.Index;
        Device = Device is null || idx.Get(Device.Id) is not { } d ? null : _main.MakeItem(d);
        Consumable = Consumable is null || idx.Get(Consumable.Id) is not { } c ? null : _main.MakeItem(c);
        Recalculate();
    }

    partial void OnDeviceQueryChanged(string value)
    {
        if (_picking) return;
        Fill(DeviceMatches, value, devices: true);
        DeviceListOpen = DeviceMatches.Count > 0 && !string.IsNullOrWhiteSpace(value);
    }

    partial void OnConsumableQueryChanged(string value)
    {
        if (_picking) return;
        Fill(ConsumableMatches, value, devices: false);
        ConsumableListOpen = ConsumableMatches.Count > 0 && !string.IsNullOrWhiteSpace(value);
    }

    private void Fill(ObservableCollection<ProductItem> target, string query, bool devices)
    {
        target.Clear();
        if (string.IsNullOrWhiteSpace(query)) return;
        foreach (var h in _main.App.Catalog.Index.Search.Search(query, 80).Where(h => h.Product.IsDevice == devices).Take(8))
            target.Add(_main.MakeItem(h.Product, h.Highlights));
    }

    [RelayCommand]
    private void PickDevice(ProductItem? item)
    {
        if (item is null) return;
        SetDevice(item);
        Recalculate();
    }

    [RelayCommand]
    private void PickConsumable(ProductItem? item)
    {
        if (item is null) return;
        SetConsumable(item);
        Recalculate();
    }

    private void SetDevice(ProductItem item)
    {
        _picking = true;
        Device = item;
        DeviceQuery = "";
        DeviceListOpen = false;
        _picking = false;
    }

    private void SetConsumable(ProductItem item)
    {
        _picking = true;
        Consumable = item;
        ConsumableQuery = "";
        ConsumableListOpen = false;
        _picking = false;
    }

    [RelayCommand] private void ClearDevice() { Device = null; Recalculate(); }
    [RelayCommand] private void ClearConsumable() { Consumable = null; Recalculate(); }
    [RelayCommand] private void Reset() { Device = null; Consumable = null; Recalculate(); }
    [RelayCommand] private void PickSuggestion(CompatItem ci)
    {
        if (ci.Item.IsDevice) SetDevice(ci.Item); else SetConsumable(ci.Item);
        Recalculate();
    }
    [RelayCommand] private void OpenProduct(ProductItem item) => _main.OpenProduct(item.Id);
    [RelayCommand] private Task OpenSource(string url) => _main.App.OpenUrlAsync(url);

    private void Recalculate()
    {
        var idx = _main.App.Catalog.Index;
        Reasons.Clear();
        ResultSources.Clear();
        Suggestions.Clear();
        var s = _main.App.Settings.Current;
        s.LastCompatDeviceId = Device?.Id ?? "";
        s.LastCompatConsumableId = Consumable?.Id ?? "";
        _main.App.Settings.Save();

        if (Device != null && Consumable != null)
        {
            var r = idx.Check(Device.Product, Consumable.Product);
            Level = r.Level;
            LevelTitle = r.Title;
            Headline = r.Headline;
            foreach (var x in r.Reasons) Reasons.Add(new ReasonItem(x.Text, x.Kind));
            foreach (var u in r.Sources) ResultSources.Add(u);
            HasResult = true;
        }
        else HasResult = false;

        // подсказки: что подходит к уже выбранному товару
        var anchor = Device ?? Consumable;
        if (anchor != null)
        {
            foreach (var (p, l) in idx.GetCompatible(anchor.Product).Take(12))
                Suggestions.Add(new CompatItem { Item = _main.MakeItem(p), Level = l.Level, Note = l.Note });
            SuggestionsTitle = anchor.IsDevice ? $"Подходит к {anchor.Name}" : $"Устройства для {anchor.Name}";
        }
        HasSuggestions = Suggestions.Count > 0;
        OnPropertyChanged(nameof(IsConfirmed));
        OnPropertyChanged(nameof(IsLimited));
        OnPropertyChanged(nameof(IsIncompatible));
        OnPropertyChanged(nameof(IsUnknown));
    }
}
