using Avalonia.Controls;
using Avalonia.VisualTree;
using TobaccoAssistant.App.ViewModels;

namespace TobaccoAssistant.App.Views;

public partial class ManageView : UserControl
{
    public ManageView() => InitializeComponent();

    private void OnLinkPicked(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox lb && lb.SelectedItem is ProductItem item && lb.DataContext is EditorViewModel ed)
        {
            ed.AddLinkCommand.Execute(item);
            lb.SelectedItem = null;
        }
    }
}
