using CommunityToolkit.Mvvm.ComponentModel;

namespace TobaccoAssistant.App.ViewModels;

/// <summary>Вариант фильтра с флажком и счётчиком.</summary>
public sealed partial class FilterOption : ObservableObject
{
    private readonly Action _changed;
    public string Label { get; }
    public object Value { get; }
    [ObservableProperty] private bool _isChecked;
    [ObservableProperty] private int _count;

    public FilterOption(string label, object value, int count, Action changed)
    {
        Label = label;
        Value = value;
        _count = count;
        _changed = changed;
    }

    partial void OnIsCheckedChanged(bool value) => _changed();
}
