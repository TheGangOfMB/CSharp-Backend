using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TobaccoAssistant.App.ViewModels;

/// <summary>Штрихкод отсканирован, но не привязан: продавец находит товар и привязывает код одним нажатием.</summary>
public sealed partial class BarcodeAssignViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    public override string Title => "Новый штрихкод";
    public override string NavKey => "";
    public string Code { get; }
    public bool ChecksumOk { get; }
    public string ChecksumText => ChecksumOk ? "Контрольная цифра EAN верна" : "Нестандартный код (не EAN/UPC) — тоже можно привязать";

    [ObservableProperty] private string _query = "";
    public ObservableCollection<ProductItem> Results { get; } = [];

    public BarcodeAssignViewModel(MainViewModel main, string code)
    {
        _main = main;
        Code = code;
        ChecksumOk = Core.Barcode.HasValidChecksum(code);
        Fill();
    }

    partial void OnQueryChanged(string value) => Fill();

    private void Fill()
    {
        Results.Clear();
        var idx = _main.App.Catalog.Index;
        if (string.IsNullOrWhiteSpace(Query))
        {
            // без запроса — последние просмотренные, это частый случай «открыл товар и пикнул его»
            foreach (var id in _main.App.Settings.Current.RecentProductIds)
                if (idx.Get(id) is { } p) Results.Add(_main.MakeItem(p));
            return;
        }
        foreach (var h in idx.Search.Search(Query, 30)) Results.Add(_main.MakeItem(h.Product, h.Highlights));
    }

    [RelayCommand]
    private void Assign(ProductItem item)
    {
        _main.RunSafe(() =>
        {
            _main.App.Catalog.AssignBarcode(item.Product, Code);
            _main.Toast($"Штрихкод {Code} привязан к «{item.Name}». Теперь товар открывается сканером");
            _main.OpenProduct(item.Id);
        }, "Не удалось привязать штрихкод");
    }

    [RelayCommand] private void Cancel() => _main.GoBackCommand.Execute(null);
}
