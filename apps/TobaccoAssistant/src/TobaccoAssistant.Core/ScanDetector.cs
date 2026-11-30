namespace TobaccoAssistant.Core;

/// <summary>
/// Отличает сканер штрихкодов от человека по скорости ввода. Сканер выдаёт символы через 1–30 мс,
/// человек — через 100+ мс. Конец кода — Enter/Tab или пауза после быстрой серии.
/// </summary>
public sealed class ScanDetector
{
    private readonly System.Text.StringBuilder _buf = new();
    private long _first, _last;
    private readonly Action<string> _onScan;
    private readonly Timer _timer;

    public int MinLength { get; set; } = 6;
    public double MaxAvgIntervalMs { get; set; } = 50;
    public double GapResetMs { get; set; } = 150;

    public ScanDetector(Action<string> onScan)
    {
        _onScan = onScan;
        _timer = new Timer(_ => OnIdle(), null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>Символ кода. time — метка времени в миллисекундах.</summary>
    public void Char(char ch, long time)
    {
        lock (_buf)
        {
            if (_buf.Length > 0 && time - _last > GapResetMs) _buf.Clear();
            if (_buf.Length == 0) _first = time;
            _buf.Append(ch);
            _last = time;
            // сканеры без Enter: код завершится по паузе
            _timer.Change((int)GapResetMs, Timeout.Infinite);
        }
    }

    /// <summary>Enter/Tab. Возвращает true, если это был конец скана.</summary>
    public bool Terminator(long time)
    {
        string? code = null;
        lock (_buf)
        {
            _timer.Change(Timeout.Infinite, Timeout.Infinite);
            if (IsFast(time)) code = _buf.ToString();
            _buf.Clear();
        }
        if (code is null) return false;
        _onScan(code);
        return true;
    }

    private bool IsFast(long now)
        => _buf.Length >= MinLength
           && now - _last <= GapResetMs
           && (_last - _first) / (double)Math.Max(1, _buf.Length - 1) <= MaxAvgIntervalMs;

    private void OnIdle()
    {
        string? code = null;
        lock (_buf)
        {
            // без терминатора принимаем только длинные цифровые коды (EAN-8 и длиннее)
            if (_buf.Length >= 8 && _buf.ToString().All(char.IsDigit)
                && (_last - _first) / (double)Math.Max(1, _buf.Length - 1) <= MaxAvgIntervalMs)
                code = _buf.ToString();
            _buf.Clear();
        }
        if (code != null) _onScan(code);
    }

    public void Reset() { lock (_buf) _buf.Clear(); }
}
