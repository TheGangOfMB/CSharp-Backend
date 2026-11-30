using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using TobaccoAssistant.Core.Search;

namespace TobaccoAssistant.App.Controls;

/// <summary>Текст с выделением совпадений поиска.</summary>
public sealed class HighlightTextBlock : TextBlock
{
    public static readonly StyledProperty<string?> SourceTextProperty = AvaloniaProperty.Register<HighlightTextBlock, string?>(nameof(SourceText));
    public static readonly StyledProperty<IReadOnlyList<HighlightSpan>?> SpansProperty = AvaloniaProperty.Register<HighlightTextBlock, IReadOnlyList<HighlightSpan>?>(nameof(Spans));
    public static readonly StyledProperty<IBrush?> HighlightBrushProperty = AvaloniaProperty.Register<HighlightTextBlock, IBrush?>(nameof(HighlightBrush));

    public string? SourceText { get => GetValue(SourceTextProperty); set => SetValue(SourceTextProperty, value); }
    public IReadOnlyList<HighlightSpan>? Spans { get => GetValue(SpansProperty); set => SetValue(SpansProperty, value); }
    public IBrush? HighlightBrush { get => GetValue(HighlightBrushProperty); set => SetValue(HighlightBrushProperty, value); }

    protected override Type StyleKeyOverride => typeof(TextBlock);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceTextProperty || change.Property == SpansProperty || change.Property == HighlightBrushProperty)
            Rebuild();
    }

    private void Rebuild()
    {
        var text = SourceText ?? "";
        var inlines = new InlineCollection();
        var spans = Spans;
        if (spans is null || spans.Count == 0)
        {
            inlines.Add(new Run(text));
        }
        else
        {
            int pos = 0;
            foreach (var s in spans.OrderBy(s => s.Start))
            {
                if (s.Start < pos || s.Start + s.Length > text.Length) continue;
                if (s.Start > pos) inlines.Add(new Run(text[pos..s.Start]));
                var run = new Run(text.Substring(s.Start, s.Length)) { FontWeight = FontWeight.Bold };
                if (HighlightBrush != null) run.Foreground = HighlightBrush;
                inlines.Add(run);
                pos = s.Start + s.Length;
            }
            if (pos < text.Length) inlines.Add(new Run(text[pos..]));
        }
        Inlines = inlines;
    }
}
