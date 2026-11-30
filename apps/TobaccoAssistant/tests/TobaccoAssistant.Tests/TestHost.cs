using TobaccoAssistant.Data;

namespace TobaccoAssistant.Tests;

public static class TestHost
{
    /// <summary>Сервис каталога в изолированной папке; исходная база берётся из выходной папки тестов.</summary>
    public static CatalogService Create(string dir)
    {
        var paths = new AppPaths(Path.Combine(dir, "data"));
        return new CatalogService(paths);
    }
}
