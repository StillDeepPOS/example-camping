using System.Globalization;
using System.Text.Json;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Common;

/// <summary>Rectangle of a site on its zone's map (1000 x 600).</summary>
public sealed record MapBox(decimal X, decimal Y, decimal W, decimal H);

/// <summary>Point of a label on a map.</summary>
public sealed record MapPoint(decimal X, decimal Y, string? Label = null);

/// <summary>
/// Drawing of a parent location (the campground, a zone): its card on the campground map (1000 x 700, where its sites
/// are drawn small), and what its own map shows (lake, beach, roads, entrance, named places). SVG paths, which Avalonia
/// reads too (Geometry.Parse).
/// </summary>
public sealed record MapDrawing(MapBox? Area, string? Lake, string? Beach, IReadOnlyList<string> Roads, MapPoint? Entrance, IReadOnlyList<MapPoint> Places);

/// <summary>Map of a zone (1000 x 600) laid in its card of the campground map: scale, then offset.</summary>
public sealed record MapFit(decimal Scale, decimal X, decimal Y);

/// <summary>What a screen shows of a location, read from its free attributes.</summary>
public sealed record SiteFacts(string? Services, int? LengthFeet, bool Lakefront, bool Shade, bool Pets, bool TentOnly, string? Features);

/// <summary>A location of the contract's plan and its place on its zone's map.</summary>
public sealed record PlanSite(StayLocation Site, MapBox Box);

/// <summary>
/// Card of a zone on the campground map, the same on every screen: its frame, the zone's map laid inside, its alleys,
/// its sites and the baseline of its name.
/// </summary>
public sealed record PlanZone(StayLocation Zone, MapBox Area, MapFit Fit, IReadOnlyList<string> Alleys, IReadOnlyList<PlanSite> Sites, MapPoint Label);

/// <summary>
/// The campground map as the contract returns it (<c>StayService.GetLocationPlan</c>, in the screen's language): tree
/// of locations (campground, zones, sites), drawing and facts of each, read from their attributes. Nothing about the
/// sale is computed here; ids stay text, as in the contract.
/// </summary>
public sealed class SitePlan
{
    public const decimal CampWidth = 1000;
    public const decimal CampHeight = 700;
    public const decimal ZoneWidth = 1000;
    public const decimal ZoneHeight = 600;
    public const decimal EntranceRadius = 9;
    public const decimal PlaceRadius = 8;

    /// <summary>Order of the location codes: numbers in order (A-2 before A-10).</summary>
    private static readonly StringComparer CodeOrder = StringComparer.Create(CultureInfo.GetCultureInfo("fr-CA"), CompareOptions.NumericOrdering);

    private readonly Dictionary<string, StayLocation> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<StayLocation>> _children;

    /// <param name="plan">Plan as the contract returns it, in the screen's language.</param> <param
    /// name="locale">Language asked of the contract (empty: the call's): a window that changes language reads its plan
    /// again.</param>
    public SitePlan(StayLocationPlan plan, string? locale = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        Plan = plan;
        Locale = locale ?? string.Empty;
        foreach (StayLocation location in plan.Locations) _byId.TryAdd(location.LocationId, location);
        _children = plan.Locations
            .GroupBy(l => l.ParentId, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.OrderBy(CodeOf, CodeOrder).ToList(), StringComparer.Ordinal);
        Root = plan.Locations.FirstOrDefault(l => l.ParentId.Length == 0 && l.BookingUnit == StayBookingUnit.Unspecified
            && Children(l.LocationId).Any(c => c.BookingUnit == StayBookingUnit.Unspecified));
    }

    /// <summary>The plan as the contract returned it.</summary>
    public StayLocationPlan Plan { get; }

    /// <summary>Language the plan was asked in; empty for the call's.</summary>
    public string Locale { get; }

    /// <summary>The plan is named in <paramref name="locale"/>.</summary>
    public bool IsIn(string? locale) => string.Equals(Locale, locale ?? string.Empty, StringComparison.Ordinal);

    /// <summary>The campground: the root location that holds the zones; null without a plan.</summary>
    public StayLocation? Root { get; }

    /// <summary>Zones of the campground, by code.</summary>
    public IReadOnlyList<StayLocation> Zones => Root is { } root ? Children(root.LocationId) : [];

    /// <summary>Locations rented by the night or by the hour (not the zones nor the campground).</summary>
    public IEnumerable<StayLocation> Bookable => Plan.Locations.Where(l => l.BookingUnit != StayBookingUnit.Unspecified);

    /// <summary>Locations rented by the night (sites, cabins).</summary>
    public IEnumerable<StayLocation> Sites => Plan.Locations.Where(l => l.BookingUnit == StayBookingUnit.Night);

    /// <summary>Locations rented by the hour (hall, sports courts).</summary>
    public IEnumerable<StayLocation> Facilities => Plan.Locations.Where(l => l.BookingUnit == StayBookingUnit.Hour);

    public StayLocation? Find(string? id) => id is null ? null : _byId.GetValueOrDefault(id);

    /// <summary>Locations under <paramref name="parentId"/>, by code (empty: the roots).</summary>
    public IReadOnlyList<StayLocation> Children(string parentId)
        => _children.TryGetValue(parentId, out List<StayLocation>? children) ? children : [];

    /// <summary>Zone of a location: its direct parent under the campground.</summary>
    public StayLocation? ZoneOf(StayLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return location.ParentId.Length > 0 ? Find(location.ParentId) : null;
    }

    /// <summary>A location's code, else its name: what its box on the map shows.</summary>
    public static string CodeOf(StayLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return location.Code.Length > 0 ? location.Code : location.Name;
    }

    public static MapBox? Box(StayLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return BoxOf(location.AttributesJson);
    }

    public static MapDrawing Drawing(StayLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return DrawingOf(location.AttributesJson);
    }

    /// <summary>
    /// A zone's map (1000 x its height) in its card, undistorted: centred, at the scale of the tighter side.
    /// </summary>
    public static MapFit Fit(MapBox area, decimal height)
    {
        ArgumentNullException.ThrowIfNull(area);
        decimal scale = Math.Min(area.W / ZoneWidth, area.H / height);
        return new MapFit(scale, area.X + ((area.W - (ZoneWidth * scale)) / 2), area.Y + ((area.H - (height * scale)) / 2));
    }

    /// <summary>Useful height of a zone's map: down to its last site and a margin, 600 at most.</summary>
    public decimal HeightOf(StayLocation zone) => HeightOf(SitesOf(zone).Select(s => s.Box));

    /// <summary>Sites of a zone that have a place on its map.</summary>
    public IReadOnlyList<PlanSite> SitesOf(StayLocation zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        List<PlanSite> sites = [];
        foreach (StayLocation site in Children(zone.LocationId))
        {
            if (Box(site) is { } box) sites.Add(new PlanSite(site, box));
        }
        return sites;
    }

    /// <summary>
    /// Cards of the zones on the campground map. A zone without a card in its attributes gets one in a grid: it stays
    /// visible and can be touched.
    /// </summary>
    public IReadOnlyList<PlanZone> Cards()
    {
        List<PlanZone> cards = [];
        int spare = 0;
        foreach (StayLocation zone in Zones)
        {
            MapDrawing drawing = Drawing(zone);
            MapBox area = drawing.Area ?? SpareArea(spare++);
            IReadOnlyList<PlanSite> sites = SitesOf(zone);
            cards.Add(new PlanZone(zone, area, Fit(area, HeightOf(sites.Select(s => s.Box))), drawing.Roads, sites, new MapPoint(area.X + 2, area.Y - 12)));
        }
        return cards;
    }

    /// <summary>Baseline of the entrance's name: above its point, to the right, off the road that leaves it.</summary>
    public static MapPoint EntranceLabel(MapPoint entrance)
    {
        ArgumentNullException.ThrowIfNull(entrance);
        return new MapPoint(entrance.X + EntranceRadius + 9, entrance.Y - 22, entrance.Label);
    }

    /// <summary>Baseline of a named place: to the right of its point.</summary>
    public static MapPoint PlaceLabel(MapPoint place)
    {
        ArgumentNullException.ThrowIfNull(place);
        return new MapPoint(place.X + PlaceRadius + 8, place.Y + 6, place.Label);
    }

    /// <summary>A location's wall time as the contract writes it (« 15:00 »); null when it cannot be read.</summary>
    public static TimeOnly? TimeOf(string? hhmm)
        => TimeOnly.TryParseExact(hhmm, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly time) ? time : null;

    public static SiteFacts Facts(StayLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return FactsOf(location.AttributesJson);
    }

    /// <summary>
    /// One line of facts: services, length, lakefront, shade, pets, most people. Services and features come from the
    /// location's attributes, as they are.
    /// </summary>
    public static string Summary(StayLocation location, CultureInfo? shown = null)
    {
        ArgumentNullException.ThrowIfNull(location);
        return Summary(Facts(location), location.HasCapacity ? location.Capacity : null, shown);
    }

    private static decimal HeightOf(IEnumerable<MapBox> boxes)
    {
        decimal? lowest = boxes.Select(b => (decimal?)(b.Y + b.H)).Max();
        return lowest is { } bottom ? Math.Min(ZoneHeight, bottom + 60) : ZoneHeight;
    }

    private static MapBox SpareArea(int index) => new(40 + (index % 3 * 320), 60 + (index / 3 * 230), 280, 168);

    private static string Summary(SiteFacts f, int? capacity, CultureInfo? shown)
    {
        bool english = ScreenCulture.IsEnglish(shown);
        CultureInfo culture = CultureInfo.GetCultureInfo(english ? "en-CA" : "fr-CA");
        List<string> parts = [];
        if (f.Services is { Length: > 0 } services) parts.Add(services);
        if (f.Features is { Length: > 0 } features) parts.Add(features);
        if (f.LengthFeet is { } length) parts.Add(english ? string.Create(culture, $"{length} ft") : string.Create(culture, $"{length} pi"));
        if (f.Lakefront) parts.Add(english ? "lakefront" : "bord de l'eau");
        if (f.Shade) parts.Add(english ? "shaded" : "ombragé");
        if (f.TentOnly) parts.Add(english ? "tents only" : "tente seulement");
        if (f.Pets) parts.Add(english ? "pets allowed" : "animaux permis");
        if (capacity is { } people) parts.Add(english ? string.Create(culture, $"{people} people max.") : string.Create(culture, $"{people} pers. max."));
        return string.Join(" · ", parts);
    }

    private static MapBox? BoxOf(string? attributesJson)
    {
        if (Map(attributesJson) is not { } map) return null;
        return Number(map, "x") is { } x && Number(map, "y") is { } y
            ? new MapBox(x, y, Number(map, "w") ?? 90, Number(map, "h") ?? 80)
            : null;
    }

    private static MapDrawing DrawingOf(string? attributesJson)
    {
        if (Map(attributesJson) is not { } map) return new MapDrawing(null, null, null, [], null, []);
        List<string> roads = map.TryGetProperty("roads", out JsonElement r) && r.ValueKind == JsonValueKind.Array
            ? [.. r.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!)]
            : [];
        List<MapPoint> places = map.TryGetProperty("places", out JsonElement p) && p.ValueKind == JsonValueKind.Array
            ? [.. p.EnumerateArray().Select(e => Point(e)).OfType<MapPoint>()]
            : [];
        MapBox? area = map.TryGetProperty("area", out JsonElement a) && Number(a, "x") is { } x && Number(a, "y") is { } y
            && Number(a, "w") is { } w && Number(a, "h") is { } h
            ? new MapBox(x, y, w, h)
            : null;
        return new MapDrawing(area, Text(map, "lake"), Text(map, "beach"), roads, Point(map, "entrance"), places);
    }

    private static SiteFacts FactsOf(string? attributesJson)
    {
        using JsonDocument doc = Parse(attributesJson);
        JsonElement a = doc.RootElement;
        return new SiteFacts(Text(a, "services"), (int?)Number(a, "length_ft"), Flag(a, "lakefront"), Flag(a, "shade"), Flag(a, "pets"),
            Flag(a, "tent_only"), Text(a, "features"));
    }

    private static JsonElement? Map(string? attributesJson)
    {
        using JsonDocument doc = Parse(attributesJson);
        return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("map", out JsonElement map) && map.ValueKind == JsonValueKind.Object
            ? map.Clone()
            : null;
    }

    private static JsonDocument Parse(string? json)
    {
        try
        {
            return JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
        }
        catch (JsonException)
        {
            return JsonDocument.Parse("{}");
        }
    }

    private static decimal? Number(JsonElement e, string name)
        => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out decimal n) ? n : null;

    private static string? Text(JsonElement e, string name)
        => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static bool Flag(JsonElement e, string name)
        => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.True;

    private static MapPoint? Point(JsonElement e, string name)
        => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out JsonElement p) ? Point(p) : null;

    private static MapPoint? Point(JsonElement p)
        => p.ValueKind == JsonValueKind.Object && Number(p, "x") is { } x && Number(p, "y") is { } y ? new MapPoint(x, y, Text(p, "label")) : null;
}
