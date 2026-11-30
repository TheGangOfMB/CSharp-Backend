using TobaccoAssistant.Core;

namespace TobaccoAssistant.Tests;

public class ScanDetectorTests
{
    private static (ScanDetector d, List<string> got) Make()
    {
        var got = new List<string>();
        return (new ScanDetector(c => { lock (got) got.Add(c); }), got);
    }

    [Fact]
    public void Fast_input_with_enter_is_scan()
    {
        var (d, got) = Make();
        long t = 1000;
        foreach (var ch in "4607012345674") d.Char(ch, t += 8);
        Assert.True(d.Terminator(t += 5));
        Assert.Equal(["4607012345674"], got);
    }

    [Fact]
    public void Slow_typing_is_not_scan()
    {
        var (d, got) = Make();
        long t = 1000;
        foreach (var ch in "4607012345674") d.Char(ch, t += 140);
        Assert.False(d.Terminator(t += 100));
        Assert.Empty(got);
    }

    [Fact]
    public void Short_fast_burst_is_not_scan()
    {
        var (d, got) = Make();
        long t = 1000;
        foreach (var ch in "123") d.Char(ch, t += 5);
        Assert.False(d.Terminator(t += 5));
        Assert.Empty(got);
    }

    [Fact]
    public void Human_text_then_scan_separated_by_pause()
    {
        var (d, got) = Make();
        long t = 1000;
        foreach (var ch in "xros") d.Char(ch, t += 150);
        t += 2000;
        foreach (var ch in "96385074") d.Char(ch, t += 10);
        Assert.True(d.Terminator(t += 10));
        Assert.Equal(["96385074"], got);
    }

    [Fact]
    public async Task Scanner_without_enter_finishes_by_pause()
    {
        var (d, got) = Make();
        long t = Environment.TickCount64;
        foreach (var ch in "4006381333931") d.Char(ch, t += 6);
        for (int i = 0; i < 40; i++) { await Task.Delay(100); lock (got) if (got.Count > 0) break; }
        lock (got) Assert.Equal(["4006381333931"], got);
    }
}
