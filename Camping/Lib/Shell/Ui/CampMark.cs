// no-double exception (file): Avalonia sizes and strokes (double API), no amount.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace StillDeep.Examples.Camping.Shell.Ui;

/// <summary>
/// The campground's mark: a tent and its fire on a copper lantern glass, drawn on 44 x 44 and scaled to the requested size.
/// A post with its own logo (<see cref="PostDesign.Logo"/>) shows it instead.
/// </summary>
public sealed class CampMark : Control
{
    public static readonly StyledProperty<double> SizeProperty = AvaloniaProperty.Register<CampMark, double>(nameof(Size), 44);

    /// <summary>Resource key of the post's logo, set by the application.</summary>
    internal const string LogoKey = "PostLogo";

    private static readonly Geometry Tent = Geometry.Parse("M22 13 L34 31 H26 L22 24.5 L18 31 H10 Z");

    static CampMark() => AffectsMeasure<CampMark>(SizeProperty);

    /// <summary>A logo file is larger than its place: averaged down, not sampled.</summary>
    public CampMark() => RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);

    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
        => Logo is { Size: { Height: > 0 } size } ? new(Size * size.Width / size.Height, Size) : new(Size, Size);

    public override void Render(DrawingContext context)
    {
        if (Logo is { } logo)
        {
            context.DrawImage(logo, new Rect(DesiredSize));
            return;
        }
        IBrush copper = Brush("CopperBrush");
        IBrush edge = Brush("CopperEdgeBrush");
        double scale = Size / 44;
        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        {
            context.DrawRectangle(copper, new Pen(edge, 1.2), new Rect(2, 2, 40, 40), 13, 13);
            context.DrawGeometry(Brush("OnCopperBrush"), null, Tent);
        }
    }

    /// <summary>Light or dark theme changed: the mark takes the other palette's copper, the logo its other file, perhaps of another width.</summary>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != ThemeVariantScope.ActualThemeVariantProperty) return;
        InvalidateMeasure();
        InvalidateVisual();
    }

    private IImage? Logo => this.TryFindResource(LogoKey, ActualThemeVariant, out object? found) ? found as IImage : null;

    private IBrush Brush(string key)
        => this.TryFindResource(key, ActualThemeVariant, out object? found) && found is IBrush brush ? brush : Brushes.Goldenrod;
}
