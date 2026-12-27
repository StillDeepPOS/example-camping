using System.Globalization;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Common;

/// <summary>
/// Texts of a location's rates (<see cref="SitePlan"/>), the same on the posts and the website: a location's rate table
/// to show, and for given dates what the engine says of them (<c>StayService.QuoteStay</c>, <c>QuoteStays</c>: total,
/// rates picked, refusal). No price is computed here. French without a culture; an English culture gives English.
/// </summary>
public static class SiteRates
{
    private const string Month = "month";
    private const string Year = "year";
    private const string NotPriceable = "stay_not_priceable";

    /// <summary>
    /// « $72.00 / night »; null without a price, or with a rate table: its price depends on the dates (season, day, length), and only
    /// the engine's quote for them says it.
    /// </summary>
    public static string? Rate(StayLocation site, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(site);
        if (site.PricedByTiers || site.UnitPrice is not { } price) return null;
        bool english = ScreenCulture.IsEnglish(culture);
        bool hourly = site.BookingUnit == StayBookingUnit.Hour;
        string unit = english ? hourly ? "hour" : "night" : hourly ? "heure" : "nuit";
        if (price.Cents == 0) return english ? $"Free, per {unit}" : $"Gratuit, à l'{unit}";
        return $"{ScreenCulture.Cents(price.Cents, culture)} / {unit}";
    }

    /// <summary>
    /// Price of a place rented by the hour (hall, courts): « $45.00 / h » at the item's price, « As per the rates » with a rate
    /// table (the engine quotes the hours asked), « Free for campers » without a price.
    /// </summary>
    public static string Hourly(StayLocation place, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(place);
        bool english = ScreenCulture.IsEnglish(culture);
        if (place.PricedByTiers) return english ? "As per the rates" : "Selon les tarifs";
        if (place.UnitPrice is { Cents: > 0 } price) return $"{ScreenCulture.Cents(price.Cents, culture)} / h";
        return english ? "Free for campers" : "Gratuit, campeurs";
    }

    /// <summary>
    /// Rates the engine picked for the dates: « Weekend package, low season + 2 × Weeknight, low season »; null without
    /// rates.
    /// </summary>
    public static string? Detail(StayQuote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);
        return quote.Picks.Count > 0
            ? string.Join(" + ", quote.Picks.GroupBy(p => p.Label, StringComparer.Ordinal).Select(g => g.Count() > 1 ? $"{g.Count()} × {g.Key}" : g.Key))
            : null;
    }

    /// <summary>
    /// Why these dates cannot be sold on a location with rates, when the engine refuses them
    /// (<c>stay_not_priceable</c>: minimum length); null when they sell, or without a rate table.
    /// </summary>
    public static string? Refusal(StayLocation site, StayQuote quote, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(site);
        ArgumentNullException.ThrowIfNull(quote);
        if (!site.PricedByTiers || quote.Priceable || quote.RefusalCode != NotPriceable) return null;
        bool monthly = site.PriceTiers.Count > 0 && site.PriceTiers.All(t => t.DurationUnit is Month or Year);
        if (ScreenCulture.IsEnglish(culture))
        {
            return monthly
                ? "This site is rented by the month at minimum, or for the full season."
                : "No rate covers exactly these dates: try other dates.";
        }
        return monthly
            ? "Ce terrain se loue au mois au minimum, ou pour la saison complète."
            : "Aucun tarif ne couvre exactement ces dates : essayez d'autres dates.";
    }
}
