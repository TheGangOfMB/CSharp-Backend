using CommunityToolkit.Mvvm.ComponentModel;

namespace TobaccoAssistant.App.ViewModels;

public abstract class ViewModelBase : ObservableObject;

/// <summary>Страница приложения (раздел в правой части окна).</summary>
public abstract class PageViewModel : ViewModelBase
{
    public abstract string Title { get; }
    /// <summary>Ключ пункта бокового меню, который подсвечивается для этой страницы.</summary>
    public abstract string NavKey { get; }
    /// <summary>Вызывается после изменения каталога, чтобы страница обновила данные.</summary>
    public virtual void OnCatalogChanged() { }
    public virtual void OnNavigatedTo() { }
}
