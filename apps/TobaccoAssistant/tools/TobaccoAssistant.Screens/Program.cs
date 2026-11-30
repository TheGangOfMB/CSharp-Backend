using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;
using TobaccoAssistant.App;
using TobaccoAssistant.App.Services;
using TobaccoAssistant.App.ViewModels;
using TobaccoAssistant.App.Views;

// Рендер всех экранов в PNG без дисплея (Avalonia.Headless + Skia) и прогон сценариев UI.
var outDir = args.Length > 0 ? args[0] : Path.Combine(Directory.GetCurrentDirectory(), "screens");
Directory.CreateDirectory(outDir);
var dataDir = Path.Combine(Path.GetTempPath(), "ta-screens-" + Guid.NewGuid().ToString("N"));

AppBuilder.Configure<App>()
    .UseSkia()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .WithInterFont()
    .SetupWithoutStarting();

var app = AppServices.Initialize(dataDir);
// немного «магазинных» данных для реалистичных экранов
void Stock(string id, int qty, decimal price, decimal buy)
{
    var p = app.Catalog.Index.Get(id)!.Clone();
    p.InStock = qty > 0; p.Quantity = qty; p.RetailPrice = price; p.PurchasePrice = buy;
    app.Catalog.Save(p, app.Catalog.Index.GetCompatible(p, true).Select(x => app.Catalog.Index.GetLink(p.IsDevice ? p.Id : x.Product.Id, p.IsDevice ? x.Product.Id : p.Id) ?? x.Link));
}
Stock("vaporesso-xros-6", 4, 2890, 1950); Stock("vaporesso-xros-corex3-08-3ml", 24, 990, 610); Stock("vaporesso-xros-corex3-12-2ml", 2, 890, 560);
Stock("voopoo-vmate-cartridge-v4-07", 12, 790, 470); Stock("geekvape-b-coil-04-boost", 1, 1290, 780); Stock("smoant-k-4-coil", 8, 1190, 700);
Stock("aspire-minican-cartridge-04", 30, 450, 260); Stock("uwell-caliburn-g5", 3, 3290, 2250); Stock("oxva-xlim-pro-4", 5, 3590, 2400);
app.Catalog.ToggleFavorite(app.Catalog.Index.Get("vaporesso-xros-corex3-08-3ml")!);
app.Catalog.ToggleFavorite(app.Catalog.Index.Get("vaporesso-xros-6")!);

int errors = 0;
var vm = new MainViewModel(app);
var w = new MainWindow { DataContext = vm, Width = 1440, Height = 900 };
w.Show();

void Pump(int frames = 6)
{
    for (int i = 0; i < frames; i++)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Thread.Sleep(60);
    }
}
void Shot(string name, int settle = 10)
{
    try
    {
        Pump(settle);
        var frame = w.CaptureRenderedFrame();
        if (frame is null) { Console.WriteLine($"! {name}: no frame"); errors++; return; }
        frame.Save(Path.Combine(outDir, name + ".png"));
        Console.WriteLine($"✓ {name}");
    }
    catch (Exception ex) { Console.WriteLine($"! {name}: {ex}"); errors++; }
}
void Step(string title, Action a)
{
    try { a(); }
    catch (Exception ex) { Console.WriteLine($"! {title}: {ex}"); errors++; }
}

Shot("01-home");
Step("search", () => { vm.SearchText = "иксрос 0.8"; });
Shot("02-search-suggest");
Step("submit", () => { vm.SubmitSearchCommand.Execute(null); });
Shot("03-search-results");
Step("search device", () => { vm.SearchText = "xros 6"; vm.IsSuggestOpen = false; vm.OpenSearch("xros 6"); });
Shot("04-search-device");
Step("catalog", () => vm.Navigate("all"));
Shot("05-catalog-grid");
Step("catalog filter", () =>
{
    var c = (CatalogViewModel)vm.CurrentPage;
    c.Brands.First(b => b.Label == "Geekvape").IsChecked = true;
});
Shot("06-catalog-filtered");
Step("table", () => { vm.Navigate("cartridges"); ((CatalogViewModel)vm.CurrentPage).IsTable = true; });
Shot("07-catalog-table");
Step("table off", () => ((CatalogViewModel)vm.CurrentPage).IsTable = false);
Step("product device", () => vm.OpenProduct("vaporesso-xros-6"));
Shot("08-product-device", 16);
Step("product consumable", () => vm.OpenProduct("voopoo-vmate-cartridge-v4-04"));
Shot("09-product-consumable", 16);
Step("compat ok", () => vm.OpenCompat("vaporesso-xros-6", "vaporesso-xros-corex3-08-3ml"));
Shot("10-compat-green");
Step("compat limited", () => vm.OpenCompat("aspire-minican-4-plus", "aspire-minican-cartridge-04"));
Shot("11-compat-yellow");
Step("compat red", () => vm.OpenCompat("voopoo-argus-g4", "vaporesso-xros-corex3-08-3ml"));
Shot("12-compat-red");
Step("compat gray", () => vm.OpenCompat("smoant-pasito-2", "smoant-k-4-coil"));
Shot("13-compat-gray");
Step("compat query", () =>
{
    vm.Navigate("compat");
    var c = (CompatibilityViewModel)vm.CurrentPage;
    c.ClearDeviceCommand.Execute(null); c.ClearConsumableCommand.Execute(null);
    c.DeviceQuery = "гиквейп б60";
});
Shot("14-compat-picking");
Step("brands", () => vm.Navigate("brands"));
Shot("15-brands");
Step("brand catalog", () => vm.OpenBrand("Smoant"));
Shot("16-brand-smoant");
Step("favorites", () => vm.Navigate("favorites"));
Shot("17-favorites");
Step("manage", () => vm.OpenEditor("geekvape-b-coil-02-boost"));
Shot("18-manage-editor", 14);
Step("manage new", () => { vm.Navigate("manage"); ((ManageViewModel)vm.CurrentPage).NewCommand.Execute("1"); });
Shot("19-manage-new");
Step("editor validation", () => { ((ManageViewModel)vm.CurrentPage).Editor!.SaveCommand.Execute(null); });
Shot("20-manage-validation");
Step("settings", () => vm.Navigate("settings"));
Shot("21-settings");
Step("light theme", () => { vm.ApplyTheme("light"); vm.Navigate("home"); });
Shot("22-home-light");
Step("light product", () => vm.OpenProduct("geekvape-b60"));
Shot("23-product-light", 16);
Step("light catalog", () => vm.Navigate("devices"));
Shot("24-catalog-light");
Step("dialog", () => { vm.ApplyTheme("dark"); vm.OpenEditor("rincoe-jellybox-nano-3"); _ = ((ManageViewModel)vm.CurrentPage).DeleteSelectedCommand.ExecuteAsync(null); });
Shot("25-delete-dialog");
Step("dialog cancel", () => vm.DialogResultCommand.Execute("0"));
Step("narrow", () => { w.Width = 1000; w.Height = 760; vm.Navigate("all"); });
Shot("26-narrow-window");
Step("toast", () => { w.Width = 1440; w.Height = 900; vm.OpenProduct("smoant-k-4-coil"); ((ProductViewModel)vm.CurrentPage).ToggleFavoriteCommand.Execute(null); });
Shot("27-toast", 8);

// --- эмуляция USB-сканера: быстрый ввод цифр + Enter ---
void Scan(string code)
{
    w.Focus();
    w.KeyTextInput(code);
    w.KeyPress(Avalonia.Input.Key.Enter, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.Enter, null);
}
Step("scan unknown", () => { vm.Navigate("home"); Pump(4); Scan("4607012345674"); });
Shot("28-scan-unknown");
Step("scan assign", () =>
{
    if (vm.CurrentPage is not BarcodeAssignViewModel a) throw new Exception("не открылся экран привязки, страница: " + vm.CurrentPage.GetType().Name);
    a.Query = "corex 0.8 3";
    a.AssignCommand.Execute(a.Results.First(r => r.Id == "vaporesso-xros-corex3-08-3ml"));
});
Step("scan known", () => { vm.Navigate("home"); Pump(4); Scan("4607012345674"); });
Step("scan check", () =>
{
    if (vm.CurrentPage is not ProductViewModel pv || pv.Product?.Id != "vaporesso-xros-corex3-08-3ml")
        throw new Exception("скан привязанного кода не открыл товар: " + vm.CurrentPage.GetType().Name);
});
Shot("29-scan-known", 12);
Step("slow typing is not a scan", () =>
{
    vm.Navigate("home"); Pump(4);
    var before = vm.CurrentPage;
    foreach (var ch in "4607012345674") { w.KeyTextInput(ch.ToString()); Thread.Sleep(150); }
    w.KeyPress(Avalonia.Input.Key.Enter, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.Enter, null);
    if (vm.CurrentPage is BarcodeAssignViewModel) throw new Exception("ручной медленный ввод ошибочно принят за скан");
});

// --- окошко поверх кассы (скан при неактивном окне справочника) ---
ScanPopup? popup = null;
vm.BackgroundScan += pvm => { popup ??= new ScanPopup(); popup.ShowFor(pvm, 10); };
void PopupShot(string name)
{
    try
    {
        Pump(10);
        var f = popup?.CaptureRenderedFrame();
        if (f is null) { Console.WriteLine($"! {name}: no popup"); errors++; return; }
        f.Save(Path.Combine(outDir, name + ".png")); Console.WriteLine($"✓ {name}");
    }
    catch (Exception ex) { Console.WriteLine($"! {name}: {ex}"); errors++; }
}
Step("bg scan known", () => vm.OnGlobalScan("4607012345674", activeWindow: false));
PopupShot("30-popup-known");
Step("bg scan unknown", () => vm.OnGlobalScan("4006381333931", activeWindow: false));
PopupShot("31-popup-unknown");
Step("popup open", () => { ((ScanPopupViewModel)popup!.DataContext!).Open(); if (vm.CurrentPage is not BarcodeAssignViewModel) throw new Exception("клик по окошку не открыл привязку"); });

// --- «Где лежит» ---
Step("search marlboro", () => { vm.Navigate("home"); Pump(3); vm.SearchText = "мальборо"; });
Shot("32-search-marlboro");
Step("marlboro page", () => { vm.IsSuggestOpen = false; vm.OpenProduct("shop-marlboro"); });
Shot("33-product-marlboro", 14);
Step("viewer", () => ((ProductViewModel)vm.CurrentPage).ViewShelfCommand.Execute(null));
Shot("34-viewer", 10);
Step("viewer close", () => vm.CloseViewerCommand.Execute(null));
Step("map", () => vm.Navigate("map"));
Shot("35-map", 14);
Step("map zone", () => { var m = (StoreMapViewModel)vm.CurrentPage; m.Selected = m.Zones.First(z => z.Name.StartsWith("Стеллаж 6")); });
Shot("36-map-stand6", 12);
Step("shop catalog", () => vm.Navigate("shop"));
Shot("37-shop-catalog", 14);
Step("vape with place", () => vm.OpenProduct("smoant-k-4-coil"));
Shot("38-k4-with-place", 14);

// --- проверка сканера ---
Step("scanner check", () =>
{
    vm.Navigate("settings");
    Pump(6);
    var sv = Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(w).OfType<Avalonia.Controls.ScrollViewer>()
        .Where(x => x.Extent.Height > x.Viewport.Height + 50).OrderByDescending(x => x.Extent.Height).First();
    sv.Offset = new Avalonia.Vector(0, 560);
});
Shot("39-scanner-check", 12);
Step("marking scan", () => { vm.HandleScan("0104607012345674215Ab3!x\u001d93abcd"); if (vm.CurrentPage is not ProductViewModel) throw new Exception("код маркировки не открыл товар"); });

var log = Path.Combine(dataDir, "app.log");
if (File.Exists(log)) { Console.WriteLine("--- app.log ---"); Console.WriteLine(File.ReadAllText(log)); }
Console.WriteLine(errors == 0 ? "OK: все сценарии выполнены" : $"ОШИБОК: {errors}");
w.Close();
try { Directory.Delete(dataDir, true); } catch { }
return errors == 0 ? 0 : 1;
