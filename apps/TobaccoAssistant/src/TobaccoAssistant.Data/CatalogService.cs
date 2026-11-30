using System.Globalization;
using System.IO.Compression;
using System.Text;
using TobaccoAssistant.Core;
using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Data;

/// <summary>
/// Фасад над базой: держит актуальный снимок каталога в памяти, сохраняет изменения,
/// импортирует/экспортирует каталог и делает резервные копии.
/// </summary>
public sealed class CatalogService
{
    private readonly CatalogRepository _repo;
    public AppPaths Paths { get; }
    public CatalogIndex Index { get; private set; } = new([], []);

    /// <summary>Срабатывает после любого изменения каталога (в потоке, который изменил данные).</summary>
    public event Action? Changed;

    public CatalogService(AppPaths paths)
    {
        Paths = paths;
        _repo = new CatalogRepository(paths.DbPath);
    }

    /// <summary>Открывает базу; при первом запуске заполняет её исходным каталогом.</summary>
    public void Initialize()
    {
        bool fresh = !_repo.DatabaseExists;
        _repo.EnsureSchema();
        if (fresh || _repo.CountProducts() == 0)
            SeedFromBundle();
        Reload();
    }

    public bool HasSeed => File.Exists(Paths.SeedCatalogPath);

    /// <summary>Загружает поставляемую с программой базу (товары, совместимость, изображения).</summary>
    public int SeedFromBundle(bool replace = false)
    {
        if (!HasSeed) return 0;
        var package = CatalogJson.Load(Paths.SeedCatalogPath);
        if (Directory.Exists(Paths.SeedImagesDir))
        {
            foreach (var file in Directory.EnumerateFiles(Paths.SeedImagesDir))
            {
                var target = Path.Combine(Paths.ImagesDir, Path.GetFileName(file));
                if (!File.Exists(target) || replace) File.Copy(file, target, overwrite: true);
            }
        }
        var (count, _) = _repo.Import(package, replace ? CatalogRepository.ImportMode.Replace : CatalogRepository.ImportMode.Merge, keepShopData: !replace);
        return count;
    }

    public void Reload()
    {
        var (products, links) = _repo.LoadAll();
        Index = new CatalogIndex(products, links);
        Changed?.Invoke();
    }

    public string? ShelfPhotoPath(Product p)
    {
        if (string.IsNullOrWhiteSpace(p.ShelfPhoto)) return null;
        var path = Path.Combine(Paths.ImagesDir, p.ShelfPhoto);
        return File.Exists(path) ? path : null;
    }

    public string? ImagePath(Product p)
    {
        if (string.IsNullOrWhiteSpace(p.ImageFile)) return null;
        var path = Path.Combine(Paths.ImagesDir, p.ImageFile);
        return File.Exists(path) ? path : null;
    }

    // ---------- изменения ----------

    public void Save(Product product, IEnumerable<CompatibilityLink> links, string? previousId = null)
    {
        product.UpdatedAt = DateTime.UtcNow;
        _repo.SaveProductWithLinks(product, links, previousId);
        Reload();
    }

    public void Delete(Product product)
    {
        _repo.Delete(product.Id);
        // изображение удаляем, только если оно больше никем не используется
        if (!string.IsNullOrWhiteSpace(product.ImageFile)
            && Index.Products.Count(p => p.ImageFile == product.ImageFile) <= 1)
        {
            var path = Path.Combine(Paths.ImagesDir, product.ImageFile);
            try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { /* файл занят — не критично */ }
        }
        Reload();
    }

    public void ToggleFavorite(Product product)
    {
        _repo.SetFavorite(product.Id, !product.IsFavorite);
        Reload();
    }

    public void SetStock(Product product, bool inStock, int quantity)
    {
        _repo.SetStock(product.Id, inStock, Math.Max(0, quantity));
        Reload();
    }

    /// <summary>Копирует выбранное пользователем изображение в папку каталога и возвращает имя файла.</summary>
    public string ImportImage(string sourcePath, string productId)
    {
        var ext = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp" or ".bmp"))
            throw new InvalidDataException("Поддерживаются изображения PNG, JPG, WEBP и BMP.");
        var name = $"{Slug.Make(productId)}-{DateTime.UtcNow:yyyyMMddHHmmss}{ext}";
        File.Copy(sourcePath, Path.Combine(Paths.ImagesDir, name), overwrite: true);
        return name;
    }

    public string ImagesDirectory => Paths.ImagesDir;

    public string NewId(string brand, string name)
    {
        var baseId = Slug.Make($"{brand} {name}");
        if (baseId.Length == 0) baseId = "product";
        var id = baseId;
        int i = 2;
        while (Index.Get(id) != null) id = $"{baseId}-{i++}";
        return id;
    }

    // ---------- импорт / экспорт ----------

    /// <summary>Экспорт: .zip (catalog.json + изображения) или .json (только данные).</summary>
    public void Export(string path)
    {
        var package = _repo.Export("Экспорт из Tobacco Assistant");
        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            File.WriteAllText(path, CatalogJson.Serialize(package), new UTF8Encoding(false));
            return;
        }
        if (File.Exists(path)) File.Delete(path);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        var entry = zip.CreateEntry("catalog.json", CompressionLevel.Optimal);
        using (var w = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
            w.Write(CatalogJson.Serialize(package));
        foreach (var file in package.Products.Select(p => p.ImageFile).Where(f => !string.IsNullOrWhiteSpace(f)).Distinct())
        {
            var full = Path.Combine(Paths.ImagesDir, file);
            if (File.Exists(full)) zip.CreateEntryFromFile(full, "images/" + file, CompressionLevel.NoCompression);
        }
    }

    /// <summary>Экспорт ассортимента в CSV (открывается в Excel).</summary>
    public void ExportCsv(string path)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Id;Производитель;Название;Категория;Сопротивление;Мощность;Объём;В наличии;Количество;Закупочная цена;Розничная цена;Штрихкоды");
        foreach (var p in Index.Products)
        {
            string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
            sb.AppendLine(string.Join(";",
                Q(p.Id), Q(p.Brand), Q(p.Name), Q(p.Category.ToRussian()),
                Q(Core.Text.Fmt.Resistance(p)), Q(Core.Text.Fmt.Power(p)), Q(Core.Text.Fmt.Capacity(p)),
                p.InStock ? "да" : "нет", p.Quantity.ToString(CultureInfo.InvariantCulture),
                p.PurchasePrice?.ToString(CultureInfo.GetCultureInfo("ru-RU")) ?? "",
                p.RetailPrice?.ToString(CultureInfo.GetCultureInfo("ru-RU")) ?? "",
                Q(string.Join(" ", p.BarcodeList))));
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }

    /// <summary>
    /// Импорт остатков из CSV (формат «CSV для Excel» из этой программы или упрощённый: Id;Количество).
    /// Обновляются только наличие, количество, цены и штрихкоды. Возвращает (обновлено, не найдено).
    /// </summary>
    public (int Updated, List<string> NotFound) ImportStockCsv(string path)
    {
        var lines = File.ReadAllLines(path, Encoding.UTF8).Where(l => l.Trim().Length > 0).ToList();
        if (lines.Count < 2) throw new InvalidDataException("Файл пустой или без строк с товарами.");
        char sep = lines[0].Count(ch => ch == ';') >= lines[0].Count(ch => ch == ',') ? ';' : ',';
        var header = ParseCsvLine(lines[0], sep).Select(h => h.Trim().ToLowerInvariant()).ToList();
        int Col(params string[] names) => header.FindIndex(h => names.Any(n => h.StartsWith(n, StringComparison.Ordinal)));
        int cId = Col("id", "артикул"), cName = Col("название", "name"), cStock = Col("в наличии", "наличие", "instock"),
            cQty = Col("количество", "кол", "остаток", "quantity"), cBuy = Col("закуп", "purchase"), cSell = Col("розн", "цена", "price"),
            cCodes = Col("штрих", "barcode", "ean");
        if (cId < 0 && cName < 0 && cCodes < 0) throw new InvalidDataException("Нужна колонка «Id», «Название» или «Штрихкоды».");

        var idx = Index;
        var updates = new List<StockUpdate>();
        var notFound = new List<string>();
        foreach (var line in lines.Skip(1))
        {
            var f = ParseCsvLine(line, sep);
            string Get(int i) => i >= 0 && i < f.Count ? f[i].Trim() : "";
            Product? p = idx.Get(Get(cId));
            if (p is null && cCodes >= 0)
                foreach (var code in Get(cCodes).Split([' ', ',', '\n'], StringSplitOptions.RemoveEmptyEntries))
                    if ((p = idx.FindByBarcode(code)) != null) break;
            if (p is null && Get(cName).Length > 0)
                p = idx.Products.FirstOrDefault(x => string.Equals(x.Name, Get(cName), StringComparison.OrdinalIgnoreCase));
            if (p is null) { notFound.Add(Get(cId).Length > 0 ? Get(cId) : Get(cName)); continue; }

            int? qty = int.TryParse(Get(cQty), out var q) ? q : null;
            bool? stock = Get(cStock).ToLowerInvariant() switch
            {
                "да" or "yes" or "1" or "true" or "есть" or "+" => true,
                "нет" or "no" or "0" or "false" or "-" => false,
                _ => qty is null ? null : qty > 0,
            };
            decimal? Money(string s) => decimal.TryParse(s.Replace(" ", "").Replace("₽", "").Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var m) ? m : null;
            var codes = cCodes >= 0 ? string.Join("\n", Get(cCodes).Split([' ', ',', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(Barcode.Normalize).Where(x => x.Length > 0)) : null;
            updates.Add(new StockUpdate(p.Id, stock, qty, Money(Get(cBuy)), Money(Get(cSell)), string.IsNullOrEmpty(codes) ? null : codes));
        }
        var n = _repo.ApplyStock(updates);
        Reload();
        return (n, notFound);
    }

    private static List<string> ParseCsvLine(string line, char sep)
    {
        var res = new List<string>();
        var sb = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char ch = line[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else sb.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == sep) { res.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(ch);
        }
        res.Add(sb.ToString());
        return res;
    }

    public int RenameZone(string from, string to)
    {
        var n = _repo.RenameZone(from, to.Trim());
        Reload();
        return n;
    }

    /// <summary>Версия поставляемой базы (из catalog.json), чтобы при обновлении программы подтягивать новые данные.</summary>
    public string BundleVersion
    {
        get
        {
            try { return HasSeed ? Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Paths.SeedCatalogPath)))[..16] : ""; }
            catch { return ""; }
        }
    }

    /// <summary>Привязывает штрихкод к товару (и отвязывает его от другого товара, если был).</summary>
    public void AssignBarcode(Product target, string code)
    {
        var n = Barcode.Normalize(code);
        if (n.Length == 0) throw new ArgumentException("Пустой штрихкод.");
        var updates = new List<StockUpdate>();
        var owner = Index.FindByBarcode(n);
        if (owner != null && owner.Id == target.Id) return;
        if (owner != null)
        {
            var rest = string.Join("\n", owner.BarcodeList.Where(b => !Barcode.Variants(Barcode.Normalize(b)).Intersect(Barcode.Variants(n)).Any()));
            _repo.SetBarcodes(owner.Id, rest);
        }
        _repo.SetBarcodes(target.Id, string.Join("\n", target.BarcodeList.Append(n).Distinct()));
        Reload();
    }

    public (int Products, int Links) Import(string path, bool replace)
    {
        CatalogPackage package;
        if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            using var zip = ZipFile.OpenRead(path);
            var entry = zip.GetEntry("catalog.json") ?? throw new InvalidDataException("В архиве нет файла catalog.json.");
            using (var r = new StreamReader(entry.Open(), Encoding.UTF8))
                package = CatalogJson.Deserialize(r.ReadToEnd());
            foreach (var img in zip.Entries.Where(e => e.FullName.StartsWith("images/", StringComparison.OrdinalIgnoreCase) && e.Length > 0))
            {
                var name = Path.GetFileName(img.FullName);
                if (string.IsNullOrWhiteSpace(name)) continue;
                img.ExtractToFile(Path.Combine(Paths.ImagesDir, name), overwrite: true);
            }
        }
        else
        {
            package = CatalogJson.Load(path);
        }
        var result = _repo.Import(package, replace ? CatalogRepository.ImportMode.Replace : CatalogRepository.ImportMode.Merge);
        Reload();
        return result;
    }

    // ---------- резервные копии ----------

    /// <summary>Создаёт резервную копию: база + изображения + настройки в одном ZIP.</summary>
    public string CreateBackup(string? targetPath = null)
    {
        targetPath ??= Path.Combine(Paths.BackupsDir, $"backup-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.zip");
        var tempDb = Path.Combine(Path.GetTempPath(), $"ta-backup-{Guid.NewGuid():N}.db");
        try
        {
            _repo.BackupDatabaseTo(tempDb);
            if (File.Exists(targetPath)) File.Delete(targetPath);
            using var zip = ZipFile.Open(targetPath, ZipArchiveMode.Create);
            zip.CreateEntryFromFile(tempDb, "catalog.db", CompressionLevel.Optimal);
            if (File.Exists(Paths.SettingsPath)) zip.CreateEntryFromFile(Paths.SettingsPath, "settings.json");
            foreach (var file in Directory.EnumerateFiles(Paths.ImagesDir))
                zip.CreateEntryFromFile(file, "images/" + Path.GetFileName(file), CompressionLevel.NoCompression);
        }
        finally
        {
            try { File.Delete(tempDb); } catch { /* временный файл */ }
        }
        return targetPath;
    }

    /// <summary>Восстанавливает базу и изображения из резервной копии. Перед этим сохраняет текущее состояние.</summary>
    public void RestoreBackup(string zipPath)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        var dbEntry = zip.GetEntry("catalog.db") ?? throw new InvalidDataException("Это не резервная копия Tobacco Assistant: нет файла catalog.db.");
        var tempDb = Path.Combine(Path.GetTempPath(), $"ta-restore-{Guid.NewGuid():N}.db");
        dbEntry.ExtractToFile(tempDb, true);
        // проверяем, что база читается
        var probe = new CatalogRepository(tempDb);
        probe.EnsureSchema();
        _ = probe.LoadAll();

        CreateBackup(Path.Combine(Paths.BackupsDir, $"before-restore-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.zip"));
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "-wal", "-shm" })
            if (File.Exists(Paths.DbPath + suffix)) File.Delete(Paths.DbPath + suffix);
        File.Copy(tempDb, Paths.DbPath, overwrite: true);
        File.Delete(tempDb);
        foreach (var img in zip.Entries.Where(e => e.FullName.StartsWith("images/", StringComparison.OrdinalIgnoreCase) && e.Length > 0))
            img.ExtractToFile(Path.Combine(Paths.ImagesDir, Path.GetFileName(img.FullName)), true);
        Reload();
    }

    /// <summary>Автоматическая резервная копия раз в день; хранятся последние <paramref name="keep"/> копий.</summary>
    public string? AutoBackupIfNeeded(int keep = 10)
    {
        var existing = Directory.EnumerateFiles(Paths.BackupsDir, "auto-*.zip").OrderByDescending(f => f).ToList();
        if (existing.Count > 0 && File.GetLastWriteTime(existing[0]).Date == DateTime.Today) return null;
        var path = CreateBackup(Path.Combine(Paths.BackupsDir, $"auto-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.zip"));
        foreach (var old in Directory.EnumerateFiles(Paths.BackupsDir, "auto-*.zip").OrderByDescending(f => f).Skip(keep))
            try { File.Delete(old); } catch (IOException) { }
        return path;
    }

    public IReadOnlyList<FileInfo> ListBackups()
        => new DirectoryInfo(Paths.BackupsDir).EnumerateFiles("*.zip").OrderByDescending(f => f.LastWriteTime).ToList();
}

public static class Slug
{
    public static string Make(string s)
    {
        var lat = Core.Search.Phonetics.Transliterate(s.ToLowerInvariant());
        var sb = new StringBuilder();
        foreach (var ch in lat)
        {
            if (ch is >= 'a' and <= 'z' or >= '0' and <= '9') sb.Append(ch);
            else if (ch == '.') continue;
            else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        return sb.ToString().Trim('-');
    }
}
