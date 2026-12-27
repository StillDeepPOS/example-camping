// no-double exception (file): Avalonia coordinates and strokes (double API), no amount.
#pragma warning disable RS0030
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;
using StillDeep.Examples.Camping.Common;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Shell.Ui;

/// <summary>
/// Map drawn from the plan of the contract (<see cref="SitePlan"/>): the whole campground, where each zone shows its sites
/// small, or one zone with its sites. Colours say the state the engine gives each site. The drawing is made once per map;
/// a new reading only changes the states.
/// </summary>
public partial class CampMap : UserControl
{
    /// <summary>Room above the campground map for the name of its highest zone.</summary>
    private const double Headroom = 24;

    /// <summary>Narrowest map: under it, on a phone, it scrolls sideways and its names stay readable.</summary>
    private const double NarrowestMap = 500;

    private readonly Dictionary<string, Border> _lots = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TextBlock> _captions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Button> _sites = new(StringComparer.Ordinal);
    private SitePlan? _drawn;
    private string _zone = string.Empty;

    public CampMap()
    {
        InitializeComponent();
        SizeChanged += (_, _) => FitWidth();
    }

    public event Action<StayLocation>? ZoneChosen;

    public event Action<StayLocation>? SiteChosen;

    /// <summary>
    /// Shows the campground, or <paramref name="zone"/>. <paramref name="stateOf"/>: state of a site; <paramref name="caption"/>:
    /// what is said beside the name of a zone; <paramref name="selected"/>: chosen site.
    /// </summary>
    public void Show(SitePlan plan, StayLocation? zone, Func<StayLocation, StayLocationState> stateOf, Func<StayLocation, string> caption, string? selected, Lang lang)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(stateOf);
        ArgumentNullException.ThrowIfNull(caption);
        ArgumentNullException.ThrowIfNull(lang);
        string shown = zone?.LocationId ?? string.Empty;
        if (!ReferenceEquals(plan, _drawn) || shown != _zone)
        {
            _drawn = plan;
            _zone = shown;
            Board.Children.Clear();
            _lots.Clear();
            _captions.Clear();
            _sites.Clear();
            if (zone is null) DrawCamp(plan, lang);
            else DrawZone(plan, zone, lang);
            FitWidth();
        }
        foreach ((string id, Border lot) in _lots)
        {
            if (plan.Find(id) is not { } site) continue;
            StayLocationState state = stateOf(site);
            foreach (string style in (string[])["booked", "inhouse", "blocked", "unread"]) lot.Classes.Set(style, StayText.Style(state) == style);
            if (!_sites.TryGetValue(id, out Button? button)) continue;
            button.Classes.Set("selected", id == selected);
            string name = $"{site.DisplayName}, {StayText.State(state, lang)}";
            AutomationProperties.SetName(button, name);
            ToolTip.SetTip(button, name);
        }
        foreach ((string id, TextBlock text) in _captions)
        {
            if (plan.Find(id) is { } place) text.Text = caption(place);
        }
    }

    /// <summary>The whole map in the room it has; narrower than its names can be read, it keeps its size and scrolls sideways.</summary>
    private void FitWidth()
    {
        bool scrolls = Bounds.Width < NarrowestMap && Board.Height > 0;
        Scroll.HorizontalScrollBarVisibility = scrolls ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        // Never wider than its height allows: no blank band beside the drawing.
        Fit.Width = scrolls ? Math.Clamp(Bounds.Height * Board.Width / Board.Height, Math.Min(Bounds.Width, NarrowestMap), NarrowestMap) : double.NaN;
    }

    private void DrawCamp(SitePlan plan, Lang lang)
    {
        Board.Width = (double)SitePlan.CampWidth;
        Board.Height = (double)SitePlan.CampHeight + Headroom;
        if (plan.Root is { } root) DrawGround(SitePlan.Drawing(root), 22, Headroom, lang);
        foreach (PlanZone card in plan.Cards())
        {
            Canvas inside = new();
            double scale = (double)card.Fit.Scale, left = (double)(card.Fit.X - card.Area.X), top = (double)(card.Fit.Y - card.Area.Y);
            foreach (string alley in card.Alleys)
            {
                inside.Children.Add(new Path
                {
                    Classes = { "alley" },
                    Data = Geometry.Parse(alley),
                    StrokeThickness = 6 / scale,
                    RenderTransformOrigin = RelativePoint.TopLeft,
                    RenderTransform = new MatrixTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(left, top)),
                });
            }
            foreach (PlanSite site in card.Sites)
            {
                Border lot = Lot(site, scale, 3, 1);
                Place(lot, left + ((double)site.Box.X * scale), top + ((double)site.Box.Y * scale));
                inside.Children.Add(lot);
            }
            Button zone = new()
            {
                Classes = { "map" },
                Width = (double)card.Area.W,
                Height = (double)card.Area.H,
                Content = new Panel { Children = { new Border { Classes = { "zone" } }, inside } },
            };
            AutomationProperties.SetName(zone, card.Zone.Name);
            zone.Click += (_, _) => ZoneChosen?.Invoke(card.Zone);
            Place(zone, (double)card.Area.X, (double)card.Area.Y + Headroom);
            Board.Children.Add(zone);

            TextBlock caption = new() { Classes = { "muted" } };
            _captions[card.Zone.LocationId] = caption;
            StackPanel label = new()
            {
                Classes = { "zone-label" },
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                IsHitTestVisible = false,
                Children = { new TextBlock { Text = card.Zone.Name, FontWeight = FontWeight.Bold }, caption },
            };
            Place(label, (double)card.Label.X, (double)card.Label.Y + Headroom - 20);
            Board.Children.Add(label);
        }
    }

    private void DrawZone(SitePlan plan, StayLocation zone, Lang lang)
    {
        Board.Width = (double)SitePlan.ZoneWidth;
        Board.Height = (double)plan.HeightOf(zone);
        DrawGround(SitePlan.Drawing(zone), 40, 0, lang);
        foreach (PlanSite site in plan.SitesOf(zone))
        {
            Border lot = Lot(site, 1, 14, 2);
            lot.Child = new TextBlock { Text = SitePlan.CodeOf(site.Site) };
            Button button = new() { Classes = { "map" }, Width = lot.Width, Height = lot.Height, Content = lot };
            button.Click += (_, _) => SiteChosen?.Invoke(site.Site);
            _sites[site.Site.LocationId] = button;
            Place(button, (double)site.Box.X, (double)site.Box.Y);
            Board.Children.Add(button);
        }
    }

    /// <summary>What does not sell: lake, beach, roads, entrance and named places.</summary>
    private void DrawGround(MapDrawing drawing, double road, double headroom, Lang lang)
    {
        if (drawing.Lake is { } lake) Board.Children.Add(Shape("lake", lake, headroom));
        if (drawing.Beach is { } beach) Board.Children.Add(Shape("beach", beach, headroom));
        foreach (string path in drawing.Roads)
        {
            Path band = Shape("road", path, headroom);
            band.StrokeThickness = road;
            Path line = Shape("road-line", path, headroom);
            line.StrokeThickness = 2;
            line.StrokeDashArray = new AvaloniaList<double>(road / 4, road / 4);
            Board.Children.Add(band);
            Board.Children.Add(line);
        }
        if (drawing.Entrance is { } entrance)
        {
            DrawPoint("entrance", entrance, SitePlan.EntranceRadius, SitePlan.EntranceLabel(entrance), entrance.Label ?? lang.L("Entrée", "Entrance"), headroom);
        }
        foreach (MapPoint place in drawing.Places) DrawPoint("place", place, SitePlan.PlaceRadius, SitePlan.PlaceLabel(place), place.Label, headroom);
    }

    private void DrawPoint(string style, MapPoint at, decimal radius, MapPoint label, string? name, double headroom)
    {
        Ellipse dot = new() { Classes = { style }, Width = (double)radius * 2, Height = (double)radius * 2 };
        Place(dot, (double)(at.X - radius), (double)(at.Y - radius) + headroom);
        Board.Children.Add(dot);
        TextBlock text = new() { Classes = { "place" }, Text = name, IsHitTestVisible = false };
        // The plan gives the baseline of a text, a canvas places its top.
        Place(text, (double)label.X, (double)label.Y + headroom - 19);
        Board.Children.Add(text);
    }

    private static Path Shape(string style, string data, double headroom)
    {
        Path path = new() { Classes = { style }, Data = Geometry.Parse(data) };
        Place(path, 0, headroom);
        return path;
    }

    private Border Lot(PlanSite site, double scale, double corner, double line)
    {
        Border lot = new()
        {
            Classes = { "lot" },
            Width = (double)site.Box.W * scale,
            Height = (double)site.Box.H * scale,
            CornerRadius = new CornerRadius(corner),
            BorderThickness = new Thickness(line),
        };
        _lots[site.Site.LocationId] = lot;
        return lot;
    }

    private static void Place(Control control, double x, double y)
    {
        Canvas.SetLeft(control, x);
        Canvas.SetTop(control, y);
    }
}
