using System.Globalization;
using System.Text;

namespace TobaccoAssistant.Core.Search;

/// <summary>Токен строки с позицией в исходном тексте (нужна для подсветки).</summary>
public readonly record struct Token(string Text, int Start, int Length, bool IsNumber)
{
    public double? Number => IsNumber && double.TryParse(Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
}

/// <summary>
/// Разбивает текст на токены: буквы и цифры отделяются друг от друга («XROS6» → «xros», «6»),
/// десятичные дроби сохраняются («0,8» → «0.8»), регистр и «ё» нормализуются.
/// </summary>
public static class Tokenizer
{
    public static List<Token> Tokenize(string? text)
    {
        var result = new List<Token>();
        if (string.IsNullOrEmpty(text)) return result;
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (char.IsDigit(c))
            {
                int start = i;
                var sb = new StringBuilder();
                while (i < text.Length)
                {
                    char ch = text[i];
                    if (char.IsDigit(ch)) { sb.Append(ch); i++; continue; }
                    // десятичный разделитель между цифрами
                    if ((ch == '.' || ch == ',') && i + 1 < text.Length && char.IsDigit(text[i + 1]) && !sb.ToString().Contains('.'))
                    { sb.Append('.'); i++; continue; }
                    break;
                }
                result.Add(new Token(sb.ToString(), start, i - start, true));
            }
            else if (char.IsLetter(c))
            {
                int start = i;
                var sb = new StringBuilder();
                while (i < text.Length && char.IsLetter(text[i]))
                {
                    sb.Append(NormalizeChar(text[i]));
                    i++;
                }
                result.Add(new Token(sb.ToString(), start, i - start, false));
            }
            else if (c is 'Ω' or 'ω')
            {
                result.Add(new Token("ом", i, 1, false));
                i++;
            }
            else i++;
        }
        return result;
    }

    private static char NormalizeChar(char c)
    {
        c = char.ToLowerInvariant(c);
        return c switch
        {
            'ё' => 'е',
            'й' => 'й',
            'ω' => 'ω',
            _ => c,
        };
    }

    public static bool IsCyrillic(string s)
    {
        foreach (var ch in s)
            if (ch is >= 'а' and <= 'я' or 'ё') return true;
        return false;
    }
}
