using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace TobaccoAssistant.App.Controls;

/// <summary>
/// Изображение товара на фирменном фоне. Если фото нет — аккуратная заглушка с монограммой бренда
/// (не эмодзи и не фото другого товара).
/// </summary>
public sealed class ProductImage : Border
{
    public static readonly StyledProperty<Bitmap?> SourceProperty = AvaloniaProperty.Register<ProductImage, Bitmap?>(nameof(Source));
    public static readonly StyledProperty<string?> MonogramProperty = AvaloniaProperty.Register<ProductImage, string?>(nameof(Monogram));
    public static readonly StyledProperty<bool> HasImageProperty = AvaloniaProperty.Register<ProductImage, bool>(nameof(HasImage), true);
    public static readonly StyledProperty<double> MonogramSizeProperty = AvaloniaProperty.Register<ProductImage, double>(nameof(MonogramSize), 40);
    public static readonly StyledProperty<Thickness> ImagePaddingProperty = AvaloniaProperty.Register<ProductImage, Thickness>(nameof(ImagePadding), new Thickness(14));

    public Bitmap? Source { get => GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public string? Monogram { get => GetValue(MonogramProperty); set => SetValue(MonogramProperty, value); }
    public bool HasImage { get => GetValue(HasImageProperty); set => SetValue(HasImageProperty, value); }
    public double MonogramSize { get => GetValue(MonogramSizeProperty); set => SetValue(MonogramSizeProperty, value); }
    public Thickness ImagePadding { get => GetValue(ImagePaddingProperty); set => SetValue(ImagePaddingProperty, value); }

    private readonly Image _image = new() { Stretch = Stretch.Uniform };
    private readonly StackPanel _placeholder;
    private readonly TextBlock _mono;
    private readonly TextBlock _caption;

    public ProductImage()
    {
        ClipToBounds = true;
        _image.Opacity = 0;
        _image.Transitions = [new Avalonia.Animation.DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(220) }];
        RenderOptions.SetBitmapInterpolationMode(_image, BitmapInterpolationMode.HighQuality);
        _mono = new TextBlock { FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Opacity = 0.55 };
        _caption = new TextBlock { Text = "Фото не добавлено", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Opacity = 0.6 };
        _placeholder = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 2, Children = { _mono, _caption } };
        Child = new Panel { Children = { _placeholder, _image } };
        this[!BackgroundProperty] = this.GetResourceObservable("ImageBg").ToBinding();
        _mono[!TextBlock.ForegroundProperty] = this.GetResourceObservable("Text3").ToBinding();
        _caption[!TextBlock.ForegroundProperty] = this.GetResourceObservable("Text3").ToBinding();
        Update();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceProperty || change.Property == MonogramProperty || change.Property == HasImageProperty
            || change.Property == MonogramSizeProperty || change.Property == ImagePaddingProperty)
            Update();
    }

    private void Update()
    {
        _image.Source = Source;
        _image.Margin = ImagePadding;
        _image.Opacity = Source is null ? 0 : 1;
        _mono.Text = Monogram ?? "";
        _mono.FontSize = MonogramSize;
        _caption.IsVisible = MonogramSize >= 28;
        _placeholder.IsVisible = Source is null && !HasImage;
    }
}
