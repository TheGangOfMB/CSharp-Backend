using System.Text;

namespace TobaccoAssistant.Core.Search;

/// <summary>
/// Транслитерация и фонетические ключи. Нужны, чтобы «иксрос», «хрос» и «xros»,
/// «гиквейп» и «geekvape», «калибурн» и «caliburn» находили одно и то же.
/// </summary>
public static class Phonetics
{
    private static readonly Dictionary<char, string> RuToLat = new()
    {
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['е'] = "e", ['ж'] = "zh",
        ['з'] = "z", ['и'] = "i", ['й'] = "y", ['к'] = "k", ['л'] = "l", ['м'] = "m", ['н'] = "n",
        ['о'] = "o", ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t", ['у'] = "u", ['ф'] = "f",
        ['х'] = "h", ['ц'] = "ts", ['ч'] = "ch", ['ш'] = "sh", ['щ'] = "sch", ['ъ'] = "", ['ы'] = "y",
        ['ь'] = "", ['э'] = "e", ['ю'] = "yu", ['я'] = "ya",
    };

    /// <summary>Стандартная транслитерация кириллицы в латиницу.</summary>
    public static string Transliterate(string s)
    {
        var sb = new StringBuilder(s.Length + 4);
        foreach (var ch in s)
            sb.Append(RuToLat.TryGetValue(ch, out var lat) ? lat : ch.ToString());
        return sb.ToString();
    }

    /// <summary>
    /// Латинские варианты русского токена. Учитываются частые способы набрать латинские
    /// названия кириллицей: «икс/экс» → x, кириллическая «х» как латинская x, «кс» → x.
    /// </summary>
    public static IReadOnlyList<string> LatinVariants(string token)
    {
        var set = new List<string>();
        void Add(string v) { if (v.Length > 0 && !set.Contains(v)) set.Add(v); }

        Add(Transliterate(token));
        // «х» часто вводят вместо латинской «x» (визуально одинаковые клавиши/буквы)
        if (token.Contains('х')) Add(Transliterate(token.Replace('х', 'x')));
        // «иксрос», «эксрос» → xros
        foreach (var prefix in new[] { "икс", "экс", "икс-" })
            if (token.StartsWith(prefix)) Add("x" + Transliterate(token[prefix.Length..]));
        if (token.Contains("кс")) Add(Transliterate(token.Replace("кс", "x")));
        return set;
    }

    /// <summary>Фонетический ключ латинского токена: сглаживает различия в написании.</summary>
    public static string Key(string latin)
    {
        if (latin.Length == 0) return latin;
        var s = latin.ToLowerInvariant();
        s = s.Replace("sch", "sh").Replace("dzh", "j").Replace("zh", "j").Replace("kh", "h")
             .Replace("ph", "f").Replace("ck", "k").Replace("qu", "kv")
             .Replace("x", "ks").Replace("w", "v").Replace("q", "k")
             .Replace("ee", "i").Replace("oo", "u").Replace("ou", "u").Replace("yu", "u").Replace("ya", "a");
        var sb = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == 'c')
            {
                // ch оставляем, иначе c → k (caliburn → kaliburn)
                if (i + 1 < s.Length && s[i + 1] == 'h') { sb.Append('c'); continue; }
                c = 'k';
            }
            if (c == 'y') c = 'i';
            if (sb.Length > 0 && sb[^1] == c) continue; // двойные буквы
            sb.Append(c);
        }
        return sb.ToString();
    }

    /// <summary>Согласный «скелет» ключа: первая буква + согласные. «xros» и «иксрос» → «ksrs»/«iksrs».</summary>
    public static string Skeleton(string key)
    {
        if (key.Length == 0) return key;
        var sb = new StringBuilder();
        for (int i = 0; i < key.Length; i++)
        {
            char c = key[i];
            bool vowel = "aeiou".IndexOf(c) >= 0;
            if (vowel && i > 0) continue;
            if (sb.Length > 0 && sb[^1] == c) continue;
            sb.Append(c);
        }
        // ведущая гласная перед согласной часто «съедается» («иксрос» vs «xros»)
        if (sb.Length > 3 && "aeiou".IndexOf(sb[0]) >= 0) sb.Remove(0, 1);
        return sb.ToString();
    }

    /// <summary>Расстояние Дамерау–Левенштейна (оптимальное выравнивание строк), без выделений в куче.</summary>
    public static int Distance(string a, string b, int max = int.MaxValue)
    {
        if (a == b) return 0;
        int n = a.Length, m = b.Length;
        if (Math.Abs(n - m) > max) return max + 1;
        if (n == 0) return m;
        if (m == 0) return n;
        if (m > 64 || n > 64) return Math.Abs(n - m) + Math.Min(n, m); // длинные строки в поиске не встречаются
        Span<int> prev2 = stackalloc int[m + 1];
        Span<int> prev = stackalloc int[m + 1];
        Span<int> cur = stackalloc int[m + 1];
        for (int j = 0; j <= m; j++) prev[j] = j;
        for (int i = 1; i <= n; i++)
        {
            cur[0] = i;
            int rowMin = cur[0];
            for (int j = 1; j <= m; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                int v = Math.Min(Math.Min(prev[j] + 1, cur[j - 1] + 1), prev[j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    v = Math.Min(v, prev2[j - 2] + 1);
                cur[j] = v;
                if (v < rowMin) rowMin = v;
            }
            if (rowMin > max) return max + 1;
            var t = prev2; prev2 = prev; prev = cur; cur = t;
        }
        return prev[m];
    }

    /// <summary>Допустимое число опечаток для слова данной длины.</summary>
    public static int AllowedTypos(int length) => length switch
    {
        <= 3 => 0,
        <= 5 => 1,
        _ => 2,
    };
}
