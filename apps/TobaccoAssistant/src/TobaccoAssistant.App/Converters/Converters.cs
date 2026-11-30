using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace TobaccoAssistant.App.Converters;

public static class Converters
{
    /// <summary>Ключ ресурса иконки → Geometry.</summary>
    public static readonly IValueConverter Icon = new FuncValueConverter<string?, Geometry?>(key =>
        key != null && Application.Current?.TryGetResource(key, Application.Current.ActualThemeVariant, out var g) == true ? g as Geometry : null);

    /// <summary>Число больше нуля → true.</summary>
    public static readonly IValueConverter Positive = new FuncValueConverter<int, bool>(n => n > 0);

    /// <summary>Индекс → bool (для сегментированных переключателей): ConverterParameter = ожидаемый индекс.</summary>
    public static readonly IValueConverter IndexEquals = new IndexEqualsConverter();

    private sealed class IndexEqualsConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is int i && int.TryParse(parameter?.ToString(), out var p) && i == p;
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is true && int.TryParse(parameter?.ToString(), out var p) ? p : Avalonia.Data.BindingOperations.DoNothing;
    }
}
