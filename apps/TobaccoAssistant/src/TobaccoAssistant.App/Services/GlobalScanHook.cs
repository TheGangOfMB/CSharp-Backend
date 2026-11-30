using System.Runtime.InteropServices;
using TobaccoAssistant.Core;

namespace TobaccoAssistant.App.Services;

/// <summary>
/// Фоновое «прослушивание» сканера штрихкодов в Windows (низкоуровневый хук клавиатуры).
/// Нажатия НЕ перехватываются: касса и другие программы получают код как обычно,
/// а справочник параллельно узнаёт, какой товар пробили.
/// </summary>
public sealed class GlobalScanHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100, WM_SYSKEYDOWN = 0x0104;
    private const int VK_RETURN = 0x0D, VK_TAB = 0x09;

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public nint dwExtraInfo; }

    private delegate nint HookProc(int nCode, nint wParam, nint lParam);

    [DllImport("user32.dll", SetLastError = true)] private static extern nint SetWindowsHookExW(int idHook, HookProc lpfn, nint hMod, uint dwThreadId);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UnhookWindowsHookEx(nint hhk);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hhk, int nCode, nint wParam, nint lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern nint GetModuleHandleW(string? lpModuleName);
    [DllImport("user32.dll")] private static extern short GetKeyState(int nVirtKey);

    private readonly HookProc _proc; // держим ссылку, иначе GC соберёт делегат
    private nint _hook;
    private readonly ScanDetector _detector;

    public bool IsActive => _hook != 0;

    /// <summary>Для проверки сканера: каждое нажатие (символ или null, если клавиша служебная; метка времени, мс).</summary>
    public Action<string, uint>? KeyObserved { get; set; }

    public GlobalScanHook(Action<string> onScan)
    {
        _proc = Callback;
        _detector = new ScanDetector(onScan);
    }

    public bool Start()
    {
        if (!OperatingSystem.IsWindows() || _hook != 0) return _hook != 0;
        _hook = SetWindowsHookExW(WH_KEYBOARD_LL, _proc, GetModuleHandleW(null), 0);
        if (_hook == 0) Log.Error($"Не удалось включить фоновое чтение сканера (код {Marshal.GetLastWin32Error()})");
        else Log.Info("Фоновое чтение сканера включено");
        return _hook != 0;
    }

    public void Stop()
    {
        if (_hook != 0) { UnhookWindowsHookEx(_hook); _hook = 0; }
        _detector.Reset();
    }

    private nint Callback(int nCode, nint wParam, nint lParam)
    {
        try
        {
            if (nCode >= 0 && (wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN))
            {
                var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                var vk = (int)k.vkCode;
                var ch = ToChar(vk);
                KeyObserved?.Invoke(vk switch { VK_RETURN => "Enter", VK_TAB => "Tab", _ => ch?.ToString() ?? $"[клавиша {vk:X2}]" }, k.time);
                if (vk is VK_RETURN or VK_TAB) _detector.Terminator(k.time);
                else if (ch is { } c) _detector.Char(c, k.time);
            }
        }
        catch (Exception ex) { Log.Error("Ошибка обработки нажатия сканера", ex); }
        return CallNextHookEx(_hook, nCode, wParam, lParam); // всегда передаём дальше — касса получает код
    }

    /// <summary>Виртуальная клавиша → символ кода (не зависит от раскладки: RU/EN одинаково).</summary>
    private static char? ToChar(int vk) => vk switch
    {
        >= 0x30 and <= 0x39 => (char)vk,                 // 0–9
        >= 0x60 and <= 0x69 => (char)('0' + vk - 0x60),  // NumPad 0–9
        >= 0x41 and <= 0x5A => (char)vk,                 // A–Z (Code128 и т.п.)
        0xBD or 0x6D => '-',
        _ => null,
    };

    public void Dispose() => Stop();
}
