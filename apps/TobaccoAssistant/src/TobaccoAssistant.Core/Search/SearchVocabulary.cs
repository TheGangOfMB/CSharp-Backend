using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Core.Search;

/// <summary>Словари для поиска: русские названия брендов/линеек, слова-намерения, единицы измерения.</summary>
public static class SearchVocabulary
{
    /// <summary>Русские и разговорные варианты брендов и линеек. Ключ — каноническое латинское слово.</summary>
    public static readonly Dictionary<string, string[]> Synonyms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vaporesso"] = ["вапорессо", "вапореса", "вапоресо", "вапорезо", "вапорессо"],
        ["xros"] = ["иксрос", "хрос", "эксрос", "хросс", "иксросс", "крос", "ксрос"],
        ["voopoo"] = ["вупу", "вупупу", "вупо", "вупо"],
        ["vmate"] = ["вмейт", "вимейт", "вмате", "ви-мейт", "вмэйт"],
        ["argus"] = ["аргус"],
        ["geekvape"] = ["гиквейп", "гикван", "гикуейп", "гиквэйп", "гик"],
        ["aegis"] = ["аегис", "эгис", "иджис", "аэгис"],
        ["boost"] = ["буст"],
        ["sonder"] = ["сондер"],
        ["wenax"] = ["венакс", "уэнакс"],
        ["smoant"] = ["смоант", "смоан"],
        ["pasito"] = ["пасито"],
        ["knight"] = ["найт", "кнайт"],
        ["aspire"] = ["аспаер", "аспайр", "аспире", "эспаер", "аспер"],
        ["minican"] = ["миникан", "миникен", "миник"],
        ["brusko"] = ["бруско", "бруско", "бруска"],
        ["uwell"] = ["ювелл", "увелл", "ювел", "увел"],
        ["caliburn"] = ["калибурн", "калибёрн", "калибур", "калик", "калибер"],
        ["oxva"] = ["оксва", "оксфа"],
        ["xlim"] = ["икслим", "хлим", "экслим", "слим", "кслим"],
        ["lost"] = ["лост"],
        ["vape"] = ["вейп", "вэйп"],
        ["ursa"] = ["урса"],
        ["smok"] = ["смок"],
        ["novo"] = ["ново"],
        ["nord"] = ["норд"],
        ["suorin"] = ["суорин", "суарин"],
        ["fero"] = ["феро"],
        ["eleaf"] = ["элиф", "илиф", "элеаф", "елиф"],
        ["icita"] = ["айсита", "исита", "иcита"],
        ["iveni"] = ["айвени", "ивени"],
        ["joyetech"] = ["джойтек", "джойтеч", "джоитек"],
        ["evio"] = ["эвио", "евио"],
        ["nexo"] = ["нексо"],
        ["rincoe"] = ["ринко", "ринкое", "ринкоу"],
        ["jellybox"] = ["джеллибокс", "желлибокс", "джелибокс"],
        ["mini"] = ["мини"],
        ["pro"] = ["про"],
        ["max"] = ["макс"],
        ["lite"] = ["лайт"],
        ["nano"] = ["нано"],
        ["ultra"] = ["ультра"],
        ["mesh"] = ["меш", "сетка", "сетчатый"],
        ["corex"] = ["корекс"],
        ["top"] = ["топ"],
        ["fill"] = ["филл"],
    };

    /// <summary>Слова, по которым понятна категория, а не модель.</summary>
    public static readonly Dictionary<string, ProductCategory> CategoryWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["картридж"] = ProductCategory.Cartridge, ["картриджи"] = ProductCategory.Cartridge, ["картриджа"] = ProductCategory.Cartridge,
        ["картридж"] = ProductCategory.Cartridge, ["под"] = ProductCategory.Cartridge, ["поды"] = ProductCategory.Cartridge,
        ["cartridge"] = ProductCategory.Cartridge, ["cartridges"] = ProductCategory.Cartridge, ["pod"] = ProductCategory.Cartridge,
        ["pods"] = ProductCategory.Cartridge, ["кар"] = ProductCategory.Cartridge, ["карик"] = ProductCategory.Cartridge,
        ["испаритель"] = ProductCategory.Coil, ["испарители"] = ProductCategory.Coil, ["испарик"] = ProductCategory.Coil,
        ["испарителя"] = ProductCategory.Coil, ["койл"] = ProductCategory.Coil, ["койлы"] = ProductCategory.Coil,
        ["coil"] = ProductCategory.Coil, ["coils"] = ProductCategory.Coil, ["испар"] = ProductCategory.Coil,
        ["устройство"] = ProductCategory.Device, ["устройства"] = ProductCategory.Device, ["девайс"] = ProductCategory.Device,
        ["подсистема"] = ProductCategory.Device, ["подсистемы"] = ProductCategory.Device, ["система"] = ProductCategory.Device,
        ["набор"] = ProductCategory.Device, ["kit"] = ProductCategory.Device, ["device"] = ProductCategory.Device,
        ["аппарат"] = ProductCategory.Device,
        ["сигареты"] = ProductCategory.Cigarettes, ["сигарета"] = ProductCategory.Cigarettes, ["сиги"] = ProductCategory.Cigarettes,
        ["папиросы"] = ProductCategory.Cigarettes,
        ["стики"] = ProductCategory.HeatSticks, ["стик"] = ProductCategory.HeatSticks,
        ["одноразка"] = ProductCategory.Disposable, ["одноразки"] = ProductCategory.Disposable, ["одноразовая"] = ProductCategory.Disposable,
        ["жидкость"] = ProductCategory.Liquid, ["жидкости"] = ProductCategory.Liquid, ["жижа"] = ProductCategory.Liquid, ["жижи"] = ProductCategory.Liquid,
        ["снюс"] = ProductCategory.Pouches, ["паучи"] = ProductCategory.Pouches,
        ["кальян"] = ProductCategory.Hookah, ["кальяна"] = ProductCategory.Hookah,
        ["сигариллы"] = ProductCategory.Cigarillos,
    };

    /// <summary>Единицы измерения — в запросе игнорируются, число остаётся.</summary>
    public static readonly HashSet<string> Units = new(StringComparer.OrdinalIgnoreCase)
    {
        "ом", "ohm", "ohms", "ω", "мл", "ml", "вт", "w", "мач", "mah", "ма", "шт", "pcs",
    };

    public static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "для", "на", "к", "и", "с", "в", "под-система", "the", "for", "with", "версия", "version",
    };

    private static Dictionary<string, string>? _reverse;

    /// <summary>Русское слово → каноническое латинское (если есть в словаре).</summary>
    public static string? Canonical(string token)
    {
        _reverse ??= BuildReverse();
        return _reverse.TryGetValue(token, out var c) ? c : null;
    }

    private static Dictionary<string, string> BuildReverse()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (canon, list) in Synonyms)
            foreach (var w in list)
                d.TryAdd(w, canon);
        return d;
    }
}
