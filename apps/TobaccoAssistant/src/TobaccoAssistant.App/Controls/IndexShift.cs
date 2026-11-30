using System.Globalization;
using Avalonia.Data.Converters;

namespace TobaccoAssistant.App.Controls;

/// <summary>Сдвиг индекса: значение -1 («все») ↔ пункт 0 списка.</summary>
public sealed class IndexShift : IValueConverter
{
    public static readonly IndexShift PlusOne = new();
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int i ? i + 1 : 0;
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is int i ? i - 1 : -1;
}
