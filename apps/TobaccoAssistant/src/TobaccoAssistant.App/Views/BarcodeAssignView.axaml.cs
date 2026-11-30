using Avalonia.Controls;
using Avalonia.Interactivity;
namespace TobaccoAssistant.App.Views;
public partial class BarcodeAssignView : UserControl
{
    public BarcodeAssignView() => InitializeComponent();
    protected override void OnLoaded(RoutedEventArgs e) { base.OnLoaded(e); QueryBox.Focus(); }
}
