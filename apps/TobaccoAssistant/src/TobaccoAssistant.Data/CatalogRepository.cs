using System.Globalization;
using Microsoft.Data.Sqlite;
using TobaccoAssistant.Core.Models;

namespace TobaccoAssistant.Data;

/// <summary>Хранилище каталога в локальной базе SQLite.</summary>
public sealed class CatalogRepository
{
    public const int SchemaVersion = 3;
    private readonly string _connectionString;
    public string DbPath { get; }

    public CatalogRepository(string dbPath)
    {
        DbPath = dbPath;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Private,
            Pooling = false, // чтобы файл БД можно было заменить при восстановлении из копии
        }.ToString();
    }

    private SqliteConnection Open()
    {
        var c = new SqliteConnection(_connectionString);
        c.Open();
        using var pragma = c.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL;";
        pragma.ExecuteNonQuery();
        return c;
    }

    public bool DatabaseExists => File.Exists(DbPath) && new FileInfo(DbPath).Length > 0;

    public void EnsureSchema()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS products (
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                brand TEXT NOT NULL,
                category INTEGER NOT NULL,
                platform TEXT NOT NULL DEFAULT '',
                aliases TEXT NOT NULL DEFAULT '',
                barcodes TEXT NOT NULL DEFAULT '',
                zone TEXT NOT NULL DEFAULT '',
                shelf TEXT NOT NULL DEFAULT '',
                shelf_photo TEXT NOT NULL DEFAULT '',
                resistance_ohm REAL NULL,
                resistance_min_ohm REAL NULL,
                resistance_max_ohm REAL NULL,
                resistance_text TEXT NOT NULL DEFAULT '',
                power_min_w REAL NULL,
                power_max_w REAL NULL,
                capacity_ml REAL NULL,
                capacity_text TEXT NOT NULL DEFAULT '',
                battery_mah INTEGER NULL,
                fill_type TEXT NOT NULL DEFAULT '',
                coil_type TEXT NOT NULL DEFAULT '',
                pack_qty INTEGER NULL,
                summary TEXT NOT NULL DEFAULT '',
                features TEXT NOT NULL DEFAULT '',
                limitations TEXT NOT NULL DEFAULT '',
                notes TEXT NOT NULL DEFAULT '',
                image_file TEXT NOT NULL DEFAULT '',
                image_source TEXT NOT NULL DEFAULT '',
                source_urls TEXT NOT NULL DEFAULT '',
                verified_on TEXT NOT NULL DEFAULT '',
                source_kind TEXT NOT NULL DEFAULT 'official',
                in_stock INTEGER NOT NULL DEFAULT 0,
                quantity INTEGER NOT NULL DEFAULT 0,
                purchase_price TEXT NULL,
                retail_price TEXT NULL,
                is_favorite INTEGER NOT NULL DEFAULT 0,
                created_at TEXT NOT NULL,
                updated_at TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_products_brand ON products(brand);
            CREATE INDEX IF NOT EXISTS ix_products_category ON products(category);
            CREATE TABLE IF NOT EXISTS compatibility (
                device_id TEXT NOT NULL REFERENCES products(id) ON DELETE CASCADE ON UPDATE CASCADE,
                consumable_id TEXT NOT NULL REFERENCES products(id) ON DELETE CASCADE ON UPDATE CASCADE,
                level INTEGER NOT NULL,
                note TEXT NOT NULL DEFAULT '',
                source_url TEXT NOT NULL DEFAULT '',
                PRIMARY KEY (device_id, consumable_id)
            );
            CREATE INDEX IF NOT EXISTS ix_compat_consumable ON compatibility(consumable_id);
            """;
        cmd.ExecuteNonQuery();
        Migrate(c);
        using var v = c.CreateCommand();
        v.CommandText = "INSERT OR REPLACE INTO meta(key, value) VALUES ('schema_version', $v);";
        v.Parameters.AddWithValue("$v", SchemaVersion.ToString(CultureInfo.InvariantCulture));
        v.ExecuteNonQuery();
    }

    /// <summary>Обновление базы, созданной прежней версией программы (без потери данных).</summary>
    private static void Migrate(SqliteConnection c)
    {
        var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var info = c.CreateCommand())
        {
            info.CommandText = "PRAGMA table_info(products);";
            using var r = info.ExecuteReader();
            while (r.Read()) cols.Add(r.GetString(1));
        }
        foreach (var col in new[] { "barcodes", "zone", "shelf", "shelf_photo" })
        {
            if (cols.Contains(col)) continue;
            using var alter = c.CreateCommand();
            alter.CommandText = $"ALTER TABLE products ADD COLUMN {col} TEXT NOT NULL DEFAULT '';";
            alter.ExecuteNonQuery();
        }
    }

    // ---------- чтение ----------

    public (List<Product> Products, List<CompatibilityLink> Links) LoadAll()
    {
        using var c = Open();
        var products = new List<Product>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT * FROM products;";
            using var r = cmd.ExecuteReader();
            while (r.Read()) products.Add(ReadProduct(r));
        }
        var links = new List<CompatibilityLink>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT device_id, consumable_id, level, note, source_url FROM compatibility;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                links.Add(new CompatibilityLink
                {
                    DeviceId = r.GetString(0),
                    ConsumableId = r.GetString(1),
                    Level = (CompatibilityLevel)r.GetInt32(2),
                    Note = r.GetString(3),
                    SourceUrl = r.GetString(4),
                });
        }
        return (products, links);
    }

    public int CountProducts()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM products;";
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static Product ReadProduct(SqliteDataReader r)
    {
        string S(string col) => r.GetString(r.GetOrdinal(col));
        double? D(string col) { var i = r.GetOrdinal(col); return r.IsDBNull(i) ? null : r.GetDouble(i); }
        int? I(string col) { var i = r.GetOrdinal(col); return r.IsDBNull(i) ? null : r.GetInt32(i); }
        decimal? M(string col)
        {
            var i = r.GetOrdinal(col);
            return r.IsDBNull(i) ? null : decimal.Parse(r.GetString(i), CultureInfo.InvariantCulture);
        }
        return new Product
        {
            Id = S("id"), Name = S("name"), Brand = S("brand"), Category = (ProductCategory)r.GetInt32(r.GetOrdinal("category")),
            Platform = S("platform"), Aliases = S("aliases"), Barcodes = S("barcodes"), Zone = S("zone"), Shelf = S("shelf"), ShelfPhoto = S("shelf_photo"),
            ResistanceOhm = D("resistance_ohm"), ResistanceMinOhm = D("resistance_min_ohm"), ResistanceMaxOhm = D("resistance_max_ohm"),
            ResistanceText = S("resistance_text"), PowerMinW = D("power_min_w"), PowerMaxW = D("power_max_w"),
            CapacityMl = D("capacity_ml"), CapacityText = S("capacity_text"), BatteryMah = I("battery_mah"),
            FillType = S("fill_type"), CoilType = S("coil_type"), PackQty = I("pack_qty"),
            Summary = S("summary"), Features = S("features"), Limitations = S("limitations"), Notes = S("notes"),
            ImageFile = S("image_file"), ImageSource = S("image_source"), SourceUrls = S("source_urls"),
            VerifiedOn = S("verified_on"), SourceKind = S("source_kind"),
            InStock = I("in_stock") == 1, Quantity = I("quantity") ?? 0,
            PurchasePrice = M("purchase_price"), RetailPrice = M("retail_price"),
            IsFavorite = I("is_favorite") == 1,
            CreatedAt = DateTime.Parse(S("created_at"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
            UpdatedAt = DateTime.Parse(S("updated_at"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
        };
    }

    // ---------- запись ----------

    private static readonly string[] Columns =
    [
        "id", "name", "brand", "category", "platform", "aliases", "barcodes", "zone", "shelf", "shelf_photo", "resistance_ohm", "resistance_min_ohm", "resistance_max_ohm",
        "resistance_text", "power_min_w", "power_max_w", "capacity_ml", "capacity_text", "battery_mah", "fill_type", "coil_type",
        "pack_qty", "summary", "features", "limitations", "notes", "image_file", "image_source", "source_urls", "verified_on",
        "source_kind", "in_stock", "quantity", "purchase_price", "retail_price", "is_favorite", "created_at", "updated_at",
    ];

    private static void Bind(SqliteCommand cmd, Product p)
    {
        object N(object? v) => v ?? DBNull.Value;
        var values = new object[]
        {
            p.Id, p.Name, p.Brand, (int)p.Category, p.Platform, p.Aliases, p.Barcodes, p.Zone, p.Shelf, p.ShelfPhoto, N(p.ResistanceOhm), N(p.ResistanceMinOhm), N(p.ResistanceMaxOhm),
            p.ResistanceText, N(p.PowerMinW), N(p.PowerMaxW), N(p.CapacityMl), p.CapacityText, N(p.BatteryMah), p.FillType, p.CoilType,
            N(p.PackQty), p.Summary, p.Features, p.Limitations, p.Notes, p.ImageFile, p.ImageSource, p.SourceUrls, p.VerifiedOn,
            p.SourceKind, p.InStock ? 1 : 0, p.Quantity,
            N(p.PurchasePrice?.ToString(CultureInfo.InvariantCulture)), N(p.RetailPrice?.ToString(CultureInfo.InvariantCulture)),
            p.IsFavorite ? 1 : 0, p.CreatedAt.ToString("O", CultureInfo.InvariantCulture), p.UpdatedAt.ToString("O", CultureInfo.InvariantCulture),
        };
        for (int i = 0; i < Columns.Length; i++) cmd.Parameters.AddWithValue("$" + Columns[i], values[i]);
    }

    private static readonly string UpsertSql =
        $"INSERT INTO products ({string.Join(", ", Columns)}) VALUES ({string.Join(", ", Columns.Select(c => "$" + c))}) " +
        $"ON CONFLICT(id) DO UPDATE SET {string.Join(", ", Columns.Skip(1).Where(c => c != "created_at").Select(c => $"{c} = excluded.{c}"))};";

    public void Upsert(Product p)
    {
        Validate(p);
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = UpsertSql;
        Bind(cmd, p);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Сохраняет товар и полностью заменяет его связи совместимости — в одной транзакции.</summary>
    public void SaveProductWithLinks(Product p, IEnumerable<CompatibilityLink> links, string? previousId = null)
    {
        Validate(p);
        using var c = Open();
        using var tx = c.BeginTransaction();
        if (previousId != null && !string.Equals(previousId, p.Id, StringComparison.Ordinal))
        {
            // переименование идентификатора: каскадно обновит связи
            using var ren = c.CreateCommand();
            ren.Transaction = tx;
            ren.CommandText = "UPDATE products SET id = $new WHERE id = $old;";
            ren.Parameters.AddWithValue("$new", p.Id);
            ren.Parameters.AddWithValue("$old", previousId);
            ren.ExecuteNonQuery();
        }
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = UpsertSql;
            Bind(cmd, p);
            cmd.ExecuteNonQuery();
        }
        using (var del = c.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM compatibility WHERE device_id = $id OR consumable_id = $id;";
            del.Parameters.AddWithValue("$id", p.Id);
            del.ExecuteNonQuery();
        }
        foreach (var l in links) InsertLink(c, tx, l);
        tx.Commit();
    }

    private static void InsertLink(SqliteConnection c, SqliteTransaction tx, CompatibilityLink l)
    {
        using var ins = c.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = """
            INSERT INTO compatibility(device_id, consumable_id, level, note, source_url) VALUES ($d, $c, $l, $n, $s)
            ON CONFLICT(device_id, consumable_id) DO UPDATE SET level = excluded.level, note = excluded.note, source_url = excluded.source_url;
            """;
        ins.Parameters.AddWithValue("$d", l.DeviceId);
        ins.Parameters.AddWithValue("$c", l.ConsumableId);
        ins.Parameters.AddWithValue("$l", (int)l.Level);
        ins.Parameters.AddWithValue("$n", l.Note ?? "");
        ins.Parameters.AddWithValue("$s", l.SourceUrl ?? "");
        ins.ExecuteNonQuery();
    }

    public void Delete(string id)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM products WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void SetFavorite(string id, bool value)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE products SET is_favorite = $v WHERE id = $id;";
        cmd.Parameters.AddWithValue("$v", value ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Переименование зоны магазина у всех товаров.</summary>
    public int RenameZone(string from, string to)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE products SET zone = $to WHERE zone = $from;";
        cmd.Parameters.AddWithValue("$to", to);
        cmd.Parameters.AddWithValue("$from", from);
        return cmd.ExecuteNonQuery();
    }

    public void SetBarcodes(string id, string barcodes)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE products SET barcodes = $b, updated_at = $u WHERE id = $id;";
        cmd.Parameters.AddWithValue("$b", barcodes);
        cmd.Parameters.AddWithValue("$u", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void SetStock(string id, bool inStock, int quantity)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE products SET in_stock = $s, quantity = $q, updated_at = $u WHERE id = $id;";
        cmd.Parameters.AddWithValue("$s", inStock ? 1 : 0);
        cmd.Parameters.AddWithValue("$q", quantity);
        cmd.Parameters.AddWithValue("$u", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public enum ImportMode { Merge, Replace }

    /// <summary>Импорт пакета. Merge — добавить/обновить по Id; Replace — заменить весь каталог.</summary>
    public (int Products, int Links) Import(CatalogPackage package, ImportMode mode, bool keepShopData = true)
    {
        foreach (var p in package.Products) Validate(p);
        using var c = Open();
        using var tx = c.BeginTransaction();
        var existing = new Dictionary<string, Product>(StringComparer.Ordinal);
        if (keepShopData && mode == ImportMode.Merge)
        {
            using var sel = c.CreateCommand();
            sel.Transaction = tx;
            sel.CommandText = "SELECT * FROM products;";
            using var r = sel.ExecuteReader();
            while (r.Read()) { var p = ReadProduct(r); existing[p.Id] = p; }
        }
        if (mode == ImportMode.Replace)
        {
            using var del = c.CreateCommand();
            del.Transaction = tx;
            del.CommandText = "DELETE FROM compatibility; DELETE FROM products;";
            del.ExecuteNonQuery();
        }
        foreach (var incoming in package.Products)
        {
            var p = incoming;
            // При слиянии данные магазина (наличие, цены, штрихкоды, избранное, заметки, фото пользователя) не затираются
            if (mode == ImportMode.Merge && keepShopData && existing.TryGetValue(p.Id, out var old))
            {
                p = incoming.Clone();
                // данные магазина берём из базы, только если они там уже заполнены
                bool hasShopData = old.InStock || old.Quantity > 0 || old.PurchasePrice != null || old.RetailPrice != null;
                if (hasShopData)
                {
                    p.InStock = old.InStock; p.Quantity = old.Quantity;
                    p.PurchasePrice = old.PurchasePrice; p.RetailPrice = old.RetailPrice;
                }
                if (old.HasLocation) { p.Zone = old.Zone; p.Shelf = old.Shelf; }
                if (old.ShelfPhoto.Length > 0) p.ShelfPhoto = old.ShelfPhoto;
                p.IsFavorite = old.IsFavorite; p.Notes = old.Notes;
                p.Barcodes = MergeBarcodes(old.Barcodes, incoming.Barcodes);
                if (old.ImageSource == "Загружено пользователем") { p.ImageFile = old.ImageFile; p.ImageSource = old.ImageSource; }
            }
            using var cmd = c.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = UpsertSql;
            Bind(cmd, p);
            cmd.ExecuteNonQuery();
        }
        var ids = new HashSet<string>(package.Products.Select(p => p.Id), StringComparer.Ordinal);
        foreach (var id in existing.Keys) ids.Add(id);
        int links = 0;
        foreach (var l in package.Compatibility)
        {
            if (!ids.Contains(l.DeviceId) || !ids.Contains(l.ConsumableId)) continue;
            InsertLink(c, tx, l);
            links++;
        }
        tx.Commit();
        return (package.Products.Count, links);
    }

    private static string MergeBarcodes(string a, string b)
        => string.Join("\n", (a + "\n" + b).Split(['\n', ';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal));

    /// <summary>Частичное обновление ассортимента: наличие, количество, цены, штрихкоды. Пустые значения не меняют поле.</summary>
    public int ApplyStock(IEnumerable<StockUpdate> updates)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        int n = 0;
        foreach (var u in updates)
        {
            var sets = new List<string>();
            using var cmd = c.CreateCommand();
            cmd.Transaction = tx;
            if (u.InStock is { } s) { sets.Add("in_stock = $s"); cmd.Parameters.AddWithValue("$s", s ? 1 : 0); }
            if (u.Quantity is { } q) { sets.Add("quantity = $q"); cmd.Parameters.AddWithValue("$q", Math.Max(0, q)); }
            if (u.PurchasePrice is { } pp) { sets.Add("purchase_price = $pp"); cmd.Parameters.AddWithValue("$pp", pp.ToString(CultureInfo.InvariantCulture)); }
            if (u.RetailPrice is { } rp) { sets.Add("retail_price = $rp"); cmd.Parameters.AddWithValue("$rp", rp.ToString(CultureInfo.InvariantCulture)); }
            if (!string.IsNullOrWhiteSpace(u.Barcodes)) { sets.Add("barcodes = $b"); cmd.Parameters.AddWithValue("$b", u.Barcodes); }
            if (sets.Count == 0) continue;
            sets.Add("updated_at = $u");
            cmd.Parameters.AddWithValue("$u", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("$id", u.Id);
            cmd.CommandText = $"UPDATE products SET {string.Join(", ", sets)} WHERE id = $id;";
            n += cmd.ExecuteNonQuery();
        }
        tx.Commit();
        return n;
    }

    public CatalogPackage Export(string note = "")
    {
        var (products, links) = LoadAll();
        return new CatalogPackage { Products = products, Compatibility = links, Note = note, ExportedAt = DateTime.UtcNow };
    }

    /// <summary>Горячая копия базы средствами SQLite (безопасно при открытом приложении).</summary>
    public void BackupDatabaseTo(string targetPath)
    {
        if (File.Exists(targetPath)) File.Delete(targetPath);
        using var src = Open();
        using var dst = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = targetPath, Pooling = false }.ToString());
        dst.Open();
        src.BackupDatabase(dst);
    }

    public static void Validate(Product p)
    {
        if (string.IsNullOrWhiteSpace(p.Id)) throw new ArgumentException("У товара не задан идентификатор.");
        if (string.IsNullOrWhiteSpace(p.Name)) throw new ArgumentException("Укажите название товара.");
        if (string.IsNullOrWhiteSpace(p.Brand)) throw new ArgumentException("Укажите производителя.");
        if (p.Quantity < 0) throw new ArgumentException("Количество не может быть отрицательным.");
        if (p.PurchasePrice < 0 || p.RetailPrice < 0) throw new ArgumentException("Цена не может быть отрицательной.");
    }
}
