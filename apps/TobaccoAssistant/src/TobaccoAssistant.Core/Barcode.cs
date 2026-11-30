namespace TobaccoAssistant.Core;

/// <summary>Работа со штрихкодами EAN-8/EAN-13/UPC-A и произвольными кодами сканера.</summary>
public static class Barcode
{
    /// <summary>Оставляет цифры и латинские буквы; убирает пробелы и служебные символы сканера.</summary>
    public static string Normalize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return "";
        var chars = code.Trim().Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray();
        return new string(chars);
    }

    /// <summary>Варианты одного кода: UPC-A (12 цифр) и EAN-13 с ведущим нулём считаются одним товаром.</summary>
    public static IEnumerable<string> Variants(string normalized)
    {
        if (normalized.Length == 0) yield break;
        yield return normalized;
        if (normalized.All(char.IsDigit))
        {
            if (normalized.Length == 12) yield return "0" + normalized;
            if (normalized.Length == 13 && normalized[0] == '0') yield return normalized[1..];
        }
    }

    /// <summary>Похоже ли на штрихкод (для строки поиска): 8–14 цифр.</summary>
    public static bool LooksLikeBarcode(string? text)
    {
        var n = Normalize(text);
        return n.Length is >= 8 and <= 14 && n.All(char.IsDigit);
    }

    /// <summary>Проверка контрольной цифры EAN-8/12/13/14 (для подсказки в редакторе).</summary>
    public static bool HasValidChecksum(string normalized)
    {
        if (normalized.Length is not (8 or 12 or 13 or 14) || !normalized.All(char.IsDigit)) return false;
        int sum = 0;
        for (int i = normalized.Length - 2, pos = 0; i >= 0; i--, pos++)
            sum += (normalized[i] - '0') * (pos % 2 == 0 ? 3 : 1);
        int check = (10 - sum % 10) % 10;
        return check == normalized[^1] - '0';
    }
}
