using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Core.Search;

/// <summary>
/// Мгновенный поиск по каталогу в памяти. Поддерживает неполные названия, опечатки,
/// русскую раскладку/транслит, сокращения и числовые параметры («xros 0.8»).
/// Индекс перестраивается целиком при изменении каталога — на сотнях товаров это доли миллисекунды.
/// </summary>
public sealed class SearchEngine
{
    private sealed class IndexedToken
    {
        public required string Raw { get; init; }
        public required string Key { get; init; }
        public required string Skeleton { get; init; }
        public bool InName { get; init; }
        public int Start { get; init; }
        public int Length { get; init; }
        public double Weight { get; init; } = 1.0;
    }

    private sealed class Entry
    {
        public required Product Product { get; init; }
        public List<IndexedToken> Tokens { get; } = [];
        public List<(double Value, bool InName, int Start, int Length)> Numbers { get; } = [];
        public int NameTokenCount { get; set; }
    }

    private readonly List<Entry> _entries = [];

    public SearchEngine(IEnumerable<Product> products) => Rebuild(products);

    public void Rebuild(IEnumerable<Product> products)
    {
        _entries.Clear();
        foreach (var p in products) _entries.Add(BuildEntry(p));
    }

    private static Entry BuildEntry(Product p)
    {
        var e = new Entry { Product = p };
        void AddText(string? text, bool inName, double weight)
        {
            foreach (var t in Tokenizer.Tokenize(text))
            {
                if (t.IsNumber)
                {
                    if (t.Number is { } n) e.Numbers.Add((n, inName, t.Start, t.Length));
                    continue;
                }
                AddWord(t.Text, inName, t.Start, t.Length, weight);
            }
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        void AddWord(string word, bool inName, int start, int length, double weight)
        {
            if (SearchVocabulary.Units.Contains(word)) return;
            if (!inName && !seen.Add(word)) return;
            if (inName) seen.Add(word);
            var latin = Tokenizer.IsCyrillic(word) ? Phonetics.Transliterate(word) : word;
            var key = Phonetics.Key(latin);
            e.Tokens.Add(new IndexedToken { Raw = word, Key = key, Skeleton = Phonetics.Skeleton(key), InName = inName, Start = start, Length = length, Weight = weight });
            // каноническое латинское слово для русских алиасов
            if (Tokenizer.IsCyrillic(word) && SearchVocabulary.Canonical(word) is { } canon)
                if (seen.Add(canon))
                    e.Tokens.Add(new IndexedToken { Raw = canon, Key = Phonetics.Key(canon), Skeleton = Phonetics.Skeleton(Phonetics.Key(canon)), InName = false, Weight = weight });
        }

        AddText(p.Name, true, 1.0);
        e.NameTokenCount = e.Tokens.Count(t => t.InName) + e.Numbers.Count(n => n.InName);
        AddText(p.Brand, false, 0.9);
        AddText(p.Platform, false, 0.9);
        AddText(p.Aliases.Replace(';', ' '), false, 0.85);
        AddText(p.Category.ToRussianPlural(), false, 0.6);
        // синонимы брендов/линеек, встречающихся в названии, — для поиска русскими словами
        foreach (var t in e.Tokens.ToList())
            if (SearchVocabulary.Synonyms.TryGetValue(t.Raw, out var syns))
                foreach (var s in syns) AddWord(s, false, 0, 0, 0.85);
        if (p.ResistanceOhm is { } r) e.Numbers.Add((r, false, -1, 0));
        return e;
    }

    // ---------------- запрос ----------------

    private sealed record QueryToken(string Raw, IReadOnlyList<string> Latin, IReadOnlyList<string> Keys, IReadOnlyList<string> Skeletons);

    private sealed record ParsedQuery(List<QueryToken> Words, List<double> Numbers, ProductCategory? Category);

    private static ParsedQuery Parse(string query)
    {
        var words = new List<QueryToken>();
        var numbers = new List<double>();
        ProductCategory? category = null;
        foreach (var t in Tokenizer.Tokenize(query))
        {
            if (t.IsNumber)
            {
                if (t.Number is { } n)
                {
                    // «08» → 0.8, «04» → 0.4
                    if (t.Text.Length == 2 && t.Text[0] == '0') n = n / 10.0;
                    numbers.Add(n);
                }
                continue;
            }
            var w = t.Text;
            if (SearchVocabulary.Units.Contains(w) || SearchVocabulary.StopWords.Contains(w)) continue;
            if (SearchVocabulary.CategoryWords.TryGetValue(w, out var cat)) { category = cat; continue; }

            var latin = new List<string>();
            if (Tokenizer.IsCyrillic(w))
            {
                if (SearchVocabulary.Canonical(w) is { } canon) latin.Add(canon);
                foreach (var v in Phonetics.LatinVariants(w)) if (!latin.Contains(v)) latin.Add(v);
                latin.Add(w); // сравнение и с русскими алиасами как есть
            }
            else latin.Add(w);
            var keys = latin.Select(l => Phonetics.Key(Tokenizer.IsCyrillic(l) ? Phonetics.Transliterate(l) : l)).Distinct().ToList();
            words.Add(new QueryToken(w, latin, keys, keys.Select(Phonetics.Skeleton).Distinct().ToList()));
        }
        return new ParsedQuery(words, numbers, category);
    }

    /// <summary>Оценка совпадения одного слова запроса с токеном товара (0 — нет совпадения).</summary>
    private static (double Score, int HighlightLen) MatchWord(QueryToken q, IndexedToken t)
    {
        double best = 0; int hl = 0;
        void Consider(double s, int len) { if (s > best) { best = s; hl = len; } }

        foreach (var l in q.Latin)
            if (l == t.Raw) return (100 * t.Weight, t.Length);
        foreach (var l in q.Latin)
        {
            if (l.Length >= 2 && t.Raw.StartsWith(l, StringComparison.Ordinal))
                Consider(80 + 20.0 * l.Length / t.Raw.Length, Math.Min(l.Length, t.Length));
            int maxTypos = Phonetics.AllowedTypos(Math.Max(l.Length, t.Raw.Length));
            if (maxTypos > 0 && l.Length >= 4 && best < 62)
            {
                int d = Phonetics.Distance(l, t.Raw, maxTypos);
                if (d <= maxTypos) Consider(62 - 10 * d, t.Length);
                // опечатка в начале длинного слова при неполном вводе: сравниваем с префиксом той же длины
                if (t.Raw.Length > l.Length + 1)
                {
                    var prefix = t.Raw[..l.Length];
                    int dp = Phonetics.Distance(l, prefix, Phonetics.AllowedTypos(l.Length));
                    if (dp <= Phonetics.AllowedTypos(l.Length)) Consider(52 - 10 * dp, Math.Min(l.Length, t.Length));
                }
            }
            if (l.Length >= 3 && t.Raw.Contains(l, StringComparison.Ordinal)) Consider(40, t.Length);
        }
        foreach (var k in q.Keys)
        {
            if (k.Length == 0) continue;
            if (k == t.Key) Consider(85, t.Length);
            else if (k.Length >= 3 && t.Key.StartsWith(k, StringComparison.Ordinal)) Consider(70, Math.Min(k.Length, t.Length));
            else
            {
                int maxTypos = Phonetics.AllowedTypos(Math.Max(k.Length, t.Key.Length));
                if (maxTypos > 0 && k.Length >= 4 && best < 57)
                {
                    int d = Phonetics.Distance(k, t.Key, maxTypos);
                    if (d <= maxTypos) Consider(57 - 10 * d, t.Length);
                }
            }
        }
        foreach (var s in q.Skeletons)
            if (s.Length >= 3 && s == t.Skeleton) Consider(50, t.Length);

        return (best * t.Weight, hl);
    }

    public IReadOnlyList<SearchHit> Search(string query, int limit = 200)
        => SearchInternal(query, limit, out _);

    private List<SearchHit> SearchInternal(string query, int limit, out ProductCategory? categoryIntent)
    {
        var q = Parse(query);
        categoryIntent = q.Category;
        if (q.Words.Count == 0 && q.Numbers.Count == 0)
        {
            if (q.Category is { } onlyCat)
                return _entries.Where(e => e.Product.Category == onlyCat)
                    .Select(e => new SearchHit { Product = e.Product, Score = 1 })
                    .OrderBy(h => h.Product.Brand).ThenBy(h => h.Product.Name).Take(limit).ToList();
            return [];
        }

        var hits = Score(q, strict: true);
        if (hits.Count == 0) hits = Score(q, strict: false);
        return hits.OrderByDescending(h => h.Score)
                   .ThenBy(h => h.Product.Category)
                   .ThenBy(h => h.Product.Name.Length)
                   .ThenBy(h => h.Product.Name, StringComparer.OrdinalIgnoreCase)
                   .Take(limit).ToList();
    }

    private List<SearchHit> Score(ParsedQuery q, bool strict)
    {
        var result = new List<SearchHit>();
        int required = q.Words.Count + q.Numbers.Count;
        foreach (var e in _entries)
        {
            double total = 0;
            int matched = 0;
            int nameMatched = 0;
            var spans = new List<HighlightSpan>();
            foreach (var w in q.Words)
            {
                double best = 0; IndexedToken? bestTok = null; int bestLen = 0;
                foreach (var t in e.Tokens)
                {
                    var (s, len) = MatchWord(w, t);
                    // при равной оценке предпочитаем токен из названия — для подсветки
                    if (s > best || (s == best && s > 0 && t.InName && bestTok is { InName: false }))
                    { best = s; bestTok = t; bestLen = len; }
                }
                if (best >= 38)
                {
                    matched++;
                    total += best;
                    if (bestTok is { InName: true })
                    {
                        nameMatched++;
                        spans.Add(new HighlightSpan(bestTok.Start, bestLen));
                    }
                    else
                    {
                        // подсветить одноимённое слово названия, если совпадение пришло через синоним
                        var nameTok = e.Tokens.FirstOrDefault(t => t.InName && bestTok != null && t.Key == bestTok.Key);
                        if (nameTok != null) { spans.Add(new HighlightSpan(nameTok.Start, nameTok.Length)); nameMatched++; }
                    }
                }
            }
            foreach (var n in q.Numbers)
            {
                bool found = false;
                foreach (var num in e.Numbers)
                {
                    if (Math.Abs(num.Value - n) < 0.0001)
                    {
                        found = true;
                        if (num.InName) { spans.Add(new HighlightSpan(num.Start, num.Length)); nameMatched++; total += 90; }
                        else total += 95; // точное совпадение сопротивления
                        break;
                    }
                }
                if (!found && e.Product.CapacityMl is { } cap && Math.Abs(cap - n) < 0.0001) { found = true; total += 45; }
                if (found) matched++;
            }

            if (matched == 0) continue;
            if (strict && matched < required) continue;
            if (!strict && matched < Math.Max(1, (int)Math.Ceiling(required / 2.0))) continue;

            // бонусы: доля совпавших слов названия, категория-намерение
            if (e.NameTokenCount > 0) total += 25.0 * nameMatched / e.NameTokenCount;
            if (q.Category is { } cat)
                total += e.Product.Category == cat ? 40 : -30;
            total /= Math.Max(1, required);

            result.Add(new SearchHit { Product = e.Product, Score = total, Highlights = MergeSpans(spans) });
        }
        return result;
    }

    private static List<HighlightSpan> MergeSpans(List<HighlightSpan> spans)
    {
        if (spans.Count <= 1) return spans;
        var sorted = spans.Where(s => s.Length > 0).OrderBy(s => s.Start).ToList();
        var merged = new List<HighlightSpan>();
        foreach (var s in sorted)
        {
            if (merged.Count > 0 && s.Start <= merged[^1].Start + merged[^1].Length)
            {
                var last = merged[^1];
                int end = Math.Max(last.Start + last.Length, s.Start + s.Length);
                merged[^1] = new HighlightSpan(last.Start, end - last.Start);
            }
            else merged.Add(s);
        }
        return merged;
    }

    /// <summary>
    /// Умный поиск: если запрос однозначно указывает на устройство — возвращает и совместимые
    /// расходники; если на расходник — совместимые устройства.
    /// </summary>
    public SmartSearchResult SmartSearch(string query, Func<Product, IReadOnlyList<(Product, CompatibilityLink)>> related, int limit = 200)
    {
        var hits = SearchInternal(query, limit, out var intent);
        SearchHit? best = null;
        if (hits.Count > 0)
        {
            var top = hits[0];
            // однозначно: единственный результат, либо явный отрыв по оценке, либо все слова попали в название
            bool clear = hits.Count == 1
                         || top.Score >= hits[1].Score * 1.08
                         || (top.Product.Category != hits[1].Product.Category && top.Score >= hits[1].Score);
            if (clear) best = top;
            else
            {
                // если первыми идут устройства одной платформы — берём первое устройство
                var firstDevice = hits.FirstOrDefault(h => h.Product.IsDevice);
                if (firstDevice != null && intent is null or ProductCategory.Device && ReferenceEquals(firstDevice, top)) best = top;
            }
        }
        return new SmartSearchResult
        {
            Query = query,
            Hits = hits,
            Best = best,
            Related = best is null ? [] : related(best.Product),
            CategoryIntent = intent,
        };
    }
}
