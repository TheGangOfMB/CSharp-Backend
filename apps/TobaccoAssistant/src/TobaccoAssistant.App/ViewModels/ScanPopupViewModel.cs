namespace TobaccoAssistant.App.ViewModels;

public sealed class ScanPopupViewModel(MainViewModel main, string code, ProductItem? item, IReadOnlyList<ProductItem> related, string relatedTitle) : ViewModelBase
{
    public string Code { get; } = code;
    public ProductItem? Item { get; } = item;
    public bool Found => Item != null;
    public IReadOnlyList<ProductItem> Related { get; } = related;
    public bool HasRelated => Related.Count > 0;
    public string RelatedTitle { get; } = relatedTitle;

    public void Open() => main.OpenFromScan(Code);
}
