using System.Globalization;
using System.Text.Json.Nodes;
using StillDeep.Extensions.Abstractions;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Plugins.Gps.Contracts;

namespace StillDeep.Examples.Camping.Common;

/// <summary>
/// Place a camper can be guided to: a site or a point of interest, on the campground map (1000 x 700). <paramref
/// name="LocationId"/>: the contract location (id as text) the place stands for.
/// </summary>
public sealed record GuidePoint(string Key, string Label, string Kind, decimal X, decimal Y, GeoPoint? Position, string? LocationId)
{
    /// <summary>The place as the gps extension measures it.</summary>
    internal PlanSpot Spot => new(X, Y, Position);
}

/// <summary>A GPS reading on the campground map: its point, the radius of its accuracy and the walk left.</summary>
public sealed record GuideFix(decimal X, decimal Y, decimal AccuracyRadius, WalkEstimate? Walk);

/// <summary>
/// Guiding a camper (gps extension): positions of the sites and points of interest, read from the contract
/// (<c>DocumentService.ListDocuments</c>), and the passage from GPS to the campground map fitted on the surveyed sites.
/// The map stays the engine's (<see cref="SitePlan"/>); the GPS says where the camper stands on it.
/// </summary>
public sealed class CampGuide
{
    /// <summary>
    /// Most documents returned by one read (<c>ListDocumentsRequest.limit</c>): a full page asks for the next one.
    /// </summary>
    private const int PageSize = 500;

    /// <summary>How far beside the map a GPS reading still belongs to the campground, in map units.</summary>
    private const decimal OutsideMargin = 150m;

    /// <summary>Largest accuracy circle drawn, in map units.</summary>
    private const decimal MaxAccuracyRadius = 300m;

    private readonly Dictionary<string, GuidePoint> _byKey;

    private CampGuide(PlanProjection? projection, IReadOnlyList<GuidePoint> places, IReadOnlyList<GuidePoint> sites)
    {
        Projection = projection;
        Places = places;
        Sites = sites;
        _byKey = places.Concat(sites).ToDictionary(p => p.Key, StringComparer.Ordinal);
    }

    /// <summary>
    /// Null while fewer than three sites are surveyed: without it, points of interest cannot be placed.
    /// </summary>
    public PlanProjection? Projection { get; }

    /// <summary>Points of interest customers may see, placed on the map, by name.</summary>
    public IReadOnlyList<GuidePoint> Places { get; }

    /// <summary>Sites drawn on the map (lots, cabins, hall), with their position when surveyed.</summary>
    public IReadOnlyList<GuidePoint> Sites { get; }

    /// <summary>Key of a map site (contract id as text): « terrain-42 ».</summary>
    public static string KeyOf(string locationId) => "terrain-" + locationId;

    public GuidePoint? Find(string? key) => key is not null && _byKey.TryGetValue(key, out GuidePoint? point) ? point : null;

    /// <summary>
    /// Reads the gps extension's documents through the post's contract; without the extension or a survey, a guide
    /// without points of interest. Places named and sorted in the language of <paramref name="culture"/> (French
    /// without one).
    /// </summary>
    public static async Task<CampGuide> LoadAsync(IntelligenceClient client, SitePlan plan, CultureInfo? culture = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(plan);
        CultureInfo shown = ScreenCulture.IsEnglish(culture) ? CultureInfo.GetCultureInfo("en-CA") : CultureInfo.GetCultureInfo("fr-CA");
        Dictionary<string, GeoPoint> positions = new(StringComparer.Ordinal);
        foreach (Document document in await AllAsync(client, GpsExtension.Position, ct).ConfigureAwait(false))
        {
            if (document.ProductId.Length > 0 && GpsExtension.PositionOf(Values(document)) is { } point) positions[document.ProductId] = point;
        }
        List<GuidePoint> sites = [];
        foreach (PlanZone card in plan.Cards())
        {
            foreach (PlanSite lot in card.Sites)
            {
                decimal x = card.Fit.X + ((lot.Box.X + (lot.Box.W / 2)) * card.Fit.Scale);
                decimal y = card.Fit.Y + ((lot.Box.Y + (lot.Box.H / 2)) * card.Fit.Scale);
                string id = lot.Site.LocationId;
                sites.Add(new GuidePoint(KeyOf(id), lot.Site.DisplayName, "site", x, y, positions.GetValueOrDefault(id), id));
            }
        }
        PlanProjection? projection = PlanProjection.Fit([.. sites.Where(s => s.Position is not null).Select(s => new PlanAnchor(s.Position!, s.X, s.Y))]);
        List<GuidePoint> places = [];
        if (projection is not null)
        {
            foreach (Document document in await AllAsync(client, GpsExtension.Place, ct).ConfigureAwait(false))
            {
                JsonObject values = Values(document);
                if (values["hidden"] is JsonValue hidden && hidden.TryGetValue(out bool yes) && yes) continue;
                if (GpsExtension.PositionOf(values) is not { } point) continue;
                (decimal x, decimal y) = projection.Project(point);
                string kind = values["kind"] is JsonValue k && k.TryGetValue(out string? code) ? code : GpsExtension.PlaceKinds.Other;
                string? location = values["location"] is JsonValue l && l.TryGetValue(out long id) ? ContractIds.Text(id) : null;
                string label = DocumentLabels.In(document.Labels, shown.Name) ?? NameOf(values, shown) ?? document.Label;
                places.Add(new GuidePoint("lieu-" + KeyPart(document.DocumentId), label, kind, x, y, point, location));
            }
        }
        return new CampGuide(projection, [.. places.OrderBy(p => p.Label, StringComparer.Create(shown, CompareOptions.IgnoreCase))], sites);
    }

    /// <summary>Walk between two places, as the gps extension counts it: by their GPS positions, else by the map; null without a survey.</summary>
    public WalkEstimate? Walk(GuidePoint from, GuidePoint to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        return WalkEstimate.Between(from.Spot, to.Spot, Projection);
    }

    /// <summary>
    /// Where a phone's GPS reading falls on the map, with the walk left to <paramref name="to"/>; null without a survey, or
    /// when the reading is outside the campground.
    /// </summary>
    public GuideFix? Locate(GeoPoint here, decimal accuracyMeters, GuidePoint? to)
    {
        ArgumentNullException.ThrowIfNull(here);
        if (Projection is not { } projection) return null;
        (decimal x, decimal y) = projection.Project(here);
        if (x is < -OutsideMargin or > SitePlan.CampWidth + OutsideMargin || y is < -OutsideMargin or > SitePlan.CampHeight + OutsideMargin) return null;
        WalkEstimate? walk = to is null ? null : WalkEstimate.Between(new PlanSpot(x, y, here), to.Spot, projection);
        return new GuideFix(x, y, Math.Min(MaxAccuracyRadius, accuracyMeters * projection.UnitsPerMeter), walk);
    }

    /// <summary>« 320 m, about 5 min on foot »; a place right there: « less than 20 m away ».</summary>
    public static string WalkText(WalkEstimate walk, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(walk);
        bool english = ScreenCulture.IsEnglish(culture);
        if (walk.Meters < 20m) return english ? "less than 20 m away" : "à moins de 20 m";
        string distance = walk.Meters < 1_000m
            ? string.Create(CultureInfo.InvariantCulture, $"{walk.Meters:0} m")
            : (walk.Meters / 1_000m).ToString("0.0", CultureInfo.GetCultureInfo(english ? "en-CA" : "fr-CA")) + " km";
        return english ? $"{distance}, about {walk.Minutes} min on foot" : $"{distance}, environ {walk.Minutes} min à pied";
    }

    /// <summary>Active documents of a type, page after page.</summary>
    private static async Task<List<Document>> AllAsync(IntelligenceClient client, string type, CancellationToken ct)
    {
        List<Document> all = [];
        while (true)
        {
            ListDocumentsResponse page = await client.Document.ListDocumentsAsync(
                new ListDocumentsRequest { TypeCode = type, Limit = PageSize, Offset = all.Count }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
            all.AddRange(page.Documents);
            if (page.Documents.Count < PageSize) return all;
        }
    }

    private static JsonObject Values(Document document)
        => JsonNode.Parse(document.ValuesJson.Length > 0 ? document.ValuesJson : "{}") as JsonObject ?? [];

    /// <summary>
    /// Name of the place in the page's language, read from its values: for a document saved before the server kept its
    /// labels per language (<c>Document.labels</c> empty).
    /// </summary>
    private static string? NameOf(JsonObject values, CultureInfo culture)
        => values["name"] is JsonObject name && FormValidator.LocalizedValue(name, culture.TwoLetterISOLanguageName) is { Length: > 0 } text ? text : null;

    /// <summary>The document in a point of interest's key, without dashes (addresses already shared keep it).</summary>
    private static string KeyPart(string documentId)
        => ContractIds.TryGuid(documentId, out Guid id) ? id.ToString("N", CultureInfo.InvariantCulture) : documentId;
}
