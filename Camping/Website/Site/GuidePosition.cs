using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using StillDeep.Examples.Camping.Common;
using StillDeep.Extensions.Abstractions;
using StillDeep.Plugins.Gps.Contracts;

namespace StillDeep.Examples.Camping.Website.Site;

/// <summary>A phone's GPS reading, sent by guide.js; kept nowhere.</summary>
internal sealed record GuideReading(decimal Latitude, decimal Longitude, decimal Accuracy, string? To);

/// <summary>What guide.js draws: the camper's point and its accuracy circle, and the sentence to show.</summary>
internal sealed record GuideShown(bool Inside, decimal X, decimal Y, decimal Radius, string? Text);

/// <summary>
/// Follows the camper on the map: the script sends the phone's position, the gps extension places it and measures the walk
/// (<see cref="CampGuide.Locate"/>). The script computes nothing. The survey is read again every minute, not at each reading.
/// </summary>
internal sealed class GuidePosition(CampPost post, TimeProvider clock)
{
    private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _reading = new(1, 1);
    private readonly Dictionary<string, (DateTimeOffset At, CampGuide Guide)> _guides = new(StringComparer.Ordinal);

    public async Task<Results<Ok<GuideShown>, BadRequest, NotFound>> PlaceAsync(GuideReading reading, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(reading);
        if (reading.Latitude is < -90m or > 90m || reading.Longitude is < -180m or > 180m || reading.Accuracy is < 0m or > 100_000m) return TypedResults.BadRequest();
        if (await GuideAsync(ct).ConfigureAwait(false) is not { } guide) return TypedResults.NotFound();
        GuidePoint? to = guide.Find(reading.To);
        if (guide.Locate(new GeoPoint(reading.Latitude, reading.Longitude), reading.Accuracy, to) is not { } fix) return TypedResults.Ok(new GuideShown(false, 0m, 0m, 0m, null));
        return TypedResults.Ok(new GuideShown(true, decimal.Round(fix.X, 1), decimal.Round(fix.Y, 1), decimal.Round(fix.AccuracyRadius, 1),
            to is not null && fix.Walk is { } walk ? StraightLine(to, walk) : null));
    }

    /// <summary>« The beach: 320 m, about 5 min on foot, in a straight line. », in the page's language.</summary>
    public static string StraightLine(GuidePoint to, WalkEstimate walk)
    {
        ArgumentNullException.ThrowIfNull(to);
        string shown = CampGuide.WalkText(walk, SiteLanguage.Current);
        return SiteLanguage.T($"{to.Label} : {shown}, en ligne droite.", $"{to.Label}: {shown}, in a straight line.");
    }

    private async Task<CampGuide?> GuideAsync(CancellationToken ct)
    {
        CultureInfo culture = SiteLanguage.Current;
        await _reading.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            DateTimeOffset now = clock.GetUtcNow();
            if (_guides.TryGetValue(culture.Name, out (DateTimeOffset At, CampGuide Guide) kept) && now - kept.At < Fresh) return kept.Guide;
            if (await post.ShownPlanAsync(ct).ConfigureAwait(false) is not { } plan) return null;
            if (await Availability.GuideAsync(post, plan, null, now.UtcDateTime, ct).ConfigureAwait(false) is not { } read) return null;
            _guides[culture.Name] = (now, read.Guide);
            return read.Guide;
        }
        finally
        {
            _reading.Release();
        }
    }
}
