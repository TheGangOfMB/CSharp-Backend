using Avalonia.Controls;
using TobaccoAssistant.App.ViewModels;

namespace TobaccoAssistant.App.Views;

public partial class CompatibilityView : UserControl
{
    public CompatibilityView() => InitializeComponent();

    private void OnDevicePicked(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is CompatibilityViewModel vm && DeviceList.SelectedItem is ProductItem item)
        {
            vm.PickDeviceCommand.Execute(item);
            DeviceList.SelectedItem = null;
        }
    }

    private void OnConsumablePicked(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is CompatibilityViewModel vm && ConsumableList.SelectedItem is ProductItem item)
        {
            vm.PickConsumableCommand.Execute(item);
            ConsumableList.SelectedItem = null;
        }
    }
}
