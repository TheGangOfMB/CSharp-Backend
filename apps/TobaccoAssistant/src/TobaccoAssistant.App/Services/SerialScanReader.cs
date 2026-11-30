using System.IO.Ports;
using System.Text;

namespace TobaccoAssistant.App.Services;

/// <summary>
/// Чтение сканера в режиме виртуального COM-порта (USB VCOM / USB CDC).
/// Так сканеры часто подключают к кассовым программам. Порт может держать открытым только одна программа.
/// </summary>
public sealed class SerialScanReader : IDisposable
{
    private readonly Action<string> _onScan;
    private readonly StringBuilder _buf = new();
    private readonly Timer _idle;
    private SerialPort? _port;

    public Action<string>? RawObserved { get; set; }
    public string? PortName => _port?.PortName;
    public bool IsOpen => _port?.IsOpen == true;

    public SerialScanReader(Action<string> onScan)
    {
        _onScan = onScan;
        _idle = new Timer(_ => Flush(), null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>Открывает порт. Возвращает null при успехе или понятное описание ошибки.</summary>
    public string? Open(string portName, int baud)
    {
        Close();
        try
        {
            var p = new SerialPort(portName, baud, Parity.None, 8, StopBits.One)
            {
                Encoding = Encoding.Latin1,
                DtrEnable = true, // некоторые сканеры в VCOM не передают данные без DTR
                RtsEnable = true,
                ReadTimeout = 500,
            };
            p.DataReceived += OnData;
            p.Open();
            _port = p;
            Log.Info($"Сканер: открыт порт {portName}");
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return $"{portName} занят другой программой — скорее всего, кассой. Одновременно порт может читать только одна программа: переведите сканер в режим клавиатуры (USB HID), тогда код получат и касса, и справочник.";
        }
        catch (FileNotFoundException) { return $"{portName} не найден — сканер отключён или порт сменился."; }
        catch (Exception ex)
        {
            Log.Error($"Не удалось открыть {portName}", ex);
            return $"Не удалось открыть {portName}: {ex.Message}";
        }
    }

    private void OnData(object sender, SerialDataReceivedEventArgs e)
    {
        try
        {
            if (sender is not SerialPort p) return;
            var data = p.ReadExisting();
            if (data.Length == 0) return;
            RawObserved?.Invoke(data);
            lock (_buf)
            {
                foreach (var ch in data)
                {
                    if (ch is '\r' or '\n') { EmitLocked(); continue; }
                    _buf.Append(ch);
                }
                // сканер без суффикса CR/LF: код закончится по паузе
                _idle.Change(_buf.Length > 0 ? 120 : Timeout.Infinite, Timeout.Infinite);
            }
        }
        catch (Exception ex) { Log.Error("Ошибка чтения COM-порта сканера", ex); }
    }

    private void Flush() { lock (_buf) EmitLocked(); }

    private void EmitLocked()
    {
        var code = _buf.ToString().Trim();
        _buf.Clear();
        if (code.Length >= 4) _onScan(code);
    }

    public void Close()
    {
        var p = _port;
        _port = null;
        if (p is null) return;
        try { p.DataReceived -= OnData; p.Close(); p.Dispose(); }
        catch (Exception ex) { Log.Error("Ошибка закрытия COM-порта", ex); }
    }

    /// <summary>Список COM-портов с подсказкой, какие из них USB (сканер обычно — USB).</summary>
    public static IReadOnlyList<string> ListPorts()
    {
        string[] names;
        try { names = SerialPort.GetPortNames(); } catch { names = []; }
        var usb = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (OperatingSystem.IsWindows())
        {
            try
            {
                using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM");
                if (key != null)
                    foreach (var v in key.GetValueNames())
                        if (v.Contains("USB", StringComparison.OrdinalIgnoreCase) || v.Contains("VCP", StringComparison.OrdinalIgnoreCase) || v.Contains("Silab", StringComparison.OrdinalIgnoreCase))
                            if (key.GetValue(v) is string port) usb.Add(port);
            }
            catch { /* нет доступа к реестру — просто без подсказки */ }
        }
        return names.Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n.Length).ThenBy(n => n, StringComparer.OrdinalIgnoreCase)
            .Select(n => usb.Contains(n) ? n + " · USB" : n).ToList();
    }

    /// <summary>«COM3 · USB» → «COM3».</summary>
    public static string StripHint(string item) => item.Split(' ')[0];

    public void Dispose() { Close(); _idle.Dispose(); }
}
