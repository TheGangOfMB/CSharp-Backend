using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace TobaccoAssistant.App.Views;

/// <summary>Окно с понятным сообщением, если база данных не открылась.</summary>
public sealed class StartupErrorWindow : Window
{
    public StartupErrorWindow(Exception ex)
    {
        Title = "Tobacco Assistant — ошибка запуска";
        Width = 560; Height = 300;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(28), Spacing = 12,
            Children =
            {
                new TextBlock { Text = "Не удалось открыть базу каталога", FontSize = 20, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = "Возможно, файл базы повреждён или занят другой программой. Подробности записаны в журнал app.log в папке данных (%LOCALAPPDATA%\\TobaccoAssistant). Можно восстановить базу из резервной копии из папки backups.", TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap, Opacity = 0.7 },
                new Button { Content = "Закрыть", HorizontalAlignment = HorizontalAlignment.Right, Command = new CommunityToolkit.Mvvm.Input.RelayCommand(Close) },
            },
        };
    }
}
