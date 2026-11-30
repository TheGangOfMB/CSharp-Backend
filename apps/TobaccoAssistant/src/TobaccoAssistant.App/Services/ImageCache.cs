using Avalonia.Media.Imaging;

namespace TobaccoAssistant.App.Services;

/// <summary>
/// Кэш изображений товаров. Картинки декодируются сразу в нужном размере (экономия памяти),
/// хранится ограниченное число последних использованных.
/// </summary>
public static class ImageCache
{
    private const int Capacity = 260;
    private static readonly Dictionary<string, Bitmap> Cache = new();
    private static readonly LinkedList<string> Order = new();
    private static readonly object Gate = new();

    public static Bitmap? Get(string? path, int width)
    {
        if (string.IsNullOrEmpty(path)) return null;
        var key = $"{path}|{width}";
        lock (Gate)
        {
            if (Cache.TryGetValue(key, out var hit))
            {
                Order.Remove(key);
                Order.AddFirst(key);
                return hit;
            }
        }
        try
        {
            if (!File.Exists(path)) return null;
            using var fs = File.OpenRead(path);
            var bmp = Bitmap.DecodeToWidth(fs, width, BitmapInterpolationMode.HighQuality);
            lock (Gate)
            {
                Cache[key] = bmp;
                Order.AddFirst(key);
                while (Order.Count > Capacity)
                {
                    var last = Order.Last!.Value;
                    Order.RemoveLast();
                    Cache.Remove(last); // Bitmap освободит GC: он может ещё отображаться
                }
            }
            return bmp;
        }
        catch (Exception ex)
        {
            Log.Error($"Не удалось загрузить изображение {path}", ex);
            return null;
        }
    }

    public static Task<Bitmap?> GetAsync(string? path, int width) => Task.Run(() => Get(path, width));

    public static void Invalidate(string? path)
    {
        if (path is null) return;
        lock (Gate)
        {
            foreach (var key in Cache.Keys.Where(k => k.StartsWith(path + "|", StringComparison.Ordinal)).ToList())
            {
                Cache.Remove(key);
                Order.Remove(key);
            }
        }
    }
}
