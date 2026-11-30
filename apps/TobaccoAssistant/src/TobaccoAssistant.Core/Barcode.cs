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

    /// <summary>
    /// Код маркировки «Честный знак» (GS1 DataMatrix: 01 + GTIN-14 + 21 + серийный номер …) → GTIN-14.
    /// Для сигаретных пачек и блоков, одноразок, жидкостей.
    /// </summary>
    public static string? ExtractGtin(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        var s = raw.Trim();
        if (s.StartsWith("]d2") || s.StartsWith("]C1") || s.StartsWith("]Q3")) s = s[3..]; // префикс символики сканера
        s = s.TrimStart('\u001d');
        if (s.Length >= 16 && s.StartsWith("01") && s.Substring(2, 14).All(char.IsDigit)) return s.Substring(2, 14);
        // табачная маркировка пачки: 14 цифр GTIN + 7 символов серии + … (без AI 01)
        if (s.Length >= 21 && s[..14].All(char.IsDigit) && HasValidChecksum(s[..14]) && !s[14..].All(char.IsDigit)) return s[..14];
        return null;
    }

    /// <summary>
    /// Код, пришедший со сканера → код для поиска товара. Обычный штрихкод остаётся как есть,
    /// из маркировки «Честный знак» берётся GTIN и приводится к EAN-13 (как на пачке).
    /// </summary>
    public static string FromScan(string? raw)
    {
        if (ExtractGtin(raw) is { } g) return g[0] == '0' ? g[1..] : g;
        return Normalize(raw);
    }

    /// <summary>Варианты одного кода: UPC-A (12 цифр) и EAN-13 с ведущим нулём считаются одним товаром.</summary>
    public static IEnumerable<string> Variants(string normalized)
    {
        if (normalized.Length == 0) yield break;
        yield return normalized;
        // GTIN-14 из маркировки → EAN-13 / UPC
        if (normalized.Length == 14 && normalized.All(char.IsDigit))
        {
            if (normalized[0] == '0') yield return normalized[1..];
            if (normalized.StartsWith("00")) yield return normalized[2..];
        }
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
