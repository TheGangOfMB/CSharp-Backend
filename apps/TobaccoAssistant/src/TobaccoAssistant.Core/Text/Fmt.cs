using System.Globalization;
using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Core.Text;

/// <summary>Форматирование значений для русскоязычного интерфейса.</summary>
public static class Fmt
{
    public static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public static string Num(double v) => v.ToString("0.##", Ru);

    public static string Ohm(double? v) => v is null ? "—" : $"{Num(v.Value)} Ом";

    public static string Range(double? min, double? max, string unit)
    {
        if (min is null && max is null) return "—";
        if (min is not null && max is not null)
            return Math.Abs(min.Value - max.Value) < 0.0001 ? $"{Num(min.Value)} {unit}" : $"{Num(min.Value)}–{Num(max.Value)} {unit}";
        if (max is not null) return $"до {Num(max.Value)} {unit}";
        return $"от {Num(min!.Value)} {unit}";
    }

    public static string Money(decimal? v) => v is null ? "—" : v.Value.ToString("#,0.##", Ru) + " ₽";

    /// <summary>Сопротивление товара для карточки.</summary>
    public static string Resistance(Product p)
    {
        if (!string.IsNullOrWhiteSpace(p.ResistanceText)) return p.ResistanceText;
        if (p.IsDevice)
            return p.ResistanceMinOhm is null && p.ResistanceMaxOhm is null ? "—" : Range(p.ResistanceMinOhm, p.ResistanceMaxOhm, "Ом");
        return Ohm(p.ResistanceOhm);
    }

    public static string Capacity(Product p)
    {
        if (!string.IsNullOrWhiteSpace(p.CapacityText)) return p.CapacityText;
        return p.CapacityMl is null ? "—" : $"{Num(p.CapacityMl.Value)} мл";
    }

    public static string Power(Product p) => Range(p.PowerMinW, p.PowerMaxW, "Вт");

    /// <summary>Краткая строка характеристик для карточки.</summary>
    public static string ShortSpecs(Product p)
    {
        var parts = new List<string>();
        if (p.IsDevice)
        {
            if (p.BatteryMah is not null) parts.Add($"{p.BatteryMah} мА·ч");
            if (p.PowerMaxW is not null) parts.Add($"до {Num(p.PowerMaxW.Value)} Вт");
            if (!string.IsNullOrWhiteSpace(p.Platform)) parts.Add($"картриджи {p.Platform}");
        }
        else if (!p.IsVape)
        {
            if (!string.IsNullOrWhiteSpace(p.Summary)) parts.Add(p.Summary);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(p.CoilType)) parts.Add(p.CoilType);
            if (p.PowerMinW is not null || p.PowerMaxW is not null) parts.Add(Power(p));
            if (p.PackQty is not null) parts.Add($"{p.PackQty} шт./уп.");
        }
        return string.Join(" · ", parts);
    }

    /// <summary>Правильная форма слова для числа: 1 устройство, 2 устройства, 5 устройств.</summary>
    public static string Plural(int n, string one, string few, string many)
    {
        var n10 = n % 10; var n100 = n % 100;
        if (n10 == 1 && n100 != 11) return one;
        if (n10 is >= 2 and <= 4 && (n100 < 12 || n100 > 14)) return few;
        return many;
    }

    public static bool TryParseDouble(string? s, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(s)) return false;
        s = s.Trim().Replace(',', '.');
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    public static string Inv(double? v) => v?.ToString(CultureInfo.InvariantCulture) ?? "";
}
