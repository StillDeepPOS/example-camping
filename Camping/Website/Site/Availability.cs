using System.Globalization;
using Google.Protobuf.Collections;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using StillDeep.Examples.Camping.Common;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Website.Site;

/// <summary>Dates asked by the camper (page address), bounded: arrival from today, 30 nights at most.</summary>
public sealed record StayDates(DateOnly Arrival, DateOnly Departure, int Party)
{
    private const string DatesInvalid = "dates_invalid";
    private const string PartyInvalid = "party_invalid";
    private const int LargestParty = 12;

    /// <summary>
    /// Refusal code of what the address asked and these dates do not follow (past day, departure before the arrival, unreadable
    /// number): the page says it instead of showing other dates in silence. Null when they are the ones asked, or when none was.
    /// </summary>
    public string? Problem { get; init; }

    public int Nights => Departure.DayNumber - Arrival.DayNumber;

    /// <summary>Dates read from the address; missing, tonight for one night, two people; impossible, the same with its <see cref="Problem"/>.</summary>
    public static StayDates Read(string? arrival, string? departure, string? party, DateOnly today)
    {
        string? problem = null;
        int people = 2;
        if (!string.IsNullOrEmpty(party) && (!int.TryParse(party, NumberStyles.None, CultureInfo.InvariantCulture, out people) || people is < 1 or > LargestParty))
        {
            problem = PartyInvalid;
            people = 2;
        }
        DateOnly from = today;
        if (!string.IsNullOrEmpty(arrival))
        {
            // The last day of the calendar has no next one to leave on.
            if (Day(arrival) is { } asked && asked >= today && asked < DateOnly.MaxValue) from = asked;
            else problem = DatesInvalid;
        }
        DateOnly to = from.AddDays(1);
        if (!string.IsNullOrEmpty(departure))
        {
            if (Day(departure) is { } asked && asked > from && asked.DayNumber - from.DayNumber <= Bookings.MaxNights) to = asked;
            else problem = DatesInvalid;
        }
        return new StayDates(from, to, people) { Problem = problem };
    }

    private static DateOnly? Day(string iso)
        => DateOnly.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly day) ? day : null;

    public string Query => string.Create(CultureInfo.InvariantCulture, $"arrivee={Arrival:yyyy-MM-dd}&depart={Departure:yyyy-MM-dd}&personnes={Party}");

    /// <summary>The nights as a contract window: arrival and departure dates.</summary>
    public StayWindow Window => new()
    {
        ArrivalDateIso = Arrival.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DepartureDateIso = Departure.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
    };
}

/// <summary>
/// State of a site for the dates: whether the engine would take a stay there (<see cref="Bookable"/>: free, in no cart), its price, or why these dates do not sell there (<see cref="Refusal"/>), and the
/// rates picked.
/// </summary>
public sealed record SiteState(StayLocation Site, StayLocationState State, bool Bookable, string? Price, string? Refusal = null, string? Detail = null);

/// <summary>Hours of the hall and sports courts the engine still sells on a day, and what it asks for those with a rate table.</summary>
public sealed class HourStates
{
    private readonly HashSet<(string Location, int Hour)> _bookable = [];
    private readonly Dictionary<(string Location, int Hour), Money> _prices = [];

    internal HourStates(int firstHour, RepeatedField<StayStateSlot> slots)
    {
        for (int slot = 0; slot < slots.Count; slot++)
        {
            foreach (StayLocationStateEntry entry in slots[slot].Items.Where(i => i.Bookable)) _bookable.Add((entry.LocationId, firstHour + slot));
        }
    }

    /// <summary>The place sells from <paramref name="hour"/> to the next hour: free, in no cart, not over; false when it was not read.</summary>
    public bool Bookable(string locationId, int hour) => _bookable.Contains((locationId, hour));

    /// <summary>The engine's price of that hour, before taxes; null when it was not asked or does not sell.</summary>
    public Money? Price(string locationId, int hour) => _prices.GetValueOrDefault((locationId, hour));

    internal void Quoted(int hour, RepeatedField<StayLocationQuote> quotes)
    {
        foreach (StayLocationQuote quoted in quotes.Where(q => q.Quote is { Priceable: true, Total: not null })) _prices[(quoted.LocationId, hour)] = quoted.Quote.Total;
    }
}

/// <summary>Guiding of a page: the gps extension's places, and the sites where the signed-in camper stays.</summary>
public sealed record GuestGuide(CampGuide Guide, IReadOnlyList<GuidePoint> Mine);

/// <summary>
/// Availability read from the contract of the website's post, in the page's language: state of the sites from noon to
/// noon (<c>StayService.ListLocationStates</c>) and their price for given dates (<c>QuoteStays</c>), grid of the hall
/// and courts (<c>ListLocationStateSlots</c>), sites where a camper stays (<c>ListStays</c>) and guiding. States,
/// prices, rates picked and refusals come from the engine. Post unreachable: null.
/// </summary>
internal static class Availability
{
    /// <summary>
    /// State of the sites for the dates, and their price when <paramref name="priced"/>; null when the post does not
    /// answer or has not started.
    /// </summary>
    public static Task<IReadOnlyList<SiteState>?> NightsAsync(CampPost post, IReadOnlyList<StayLocation> sites, StayDates dates, bool priced, CancellationToken ct)
        => post.Contract is { } contract
            ? NightsAsync(contract.In(SiteLanguage.Current), sites, dates, priced, ct)
            : Task.FromResult<IReadOnlyList<SiteState>?>(null);

    internal static async Task<IReadOnlyList<SiteState>?> NightsAsync(
        PageContract page, IReadOnlyList<StayLocation> sites, StayDates dates, bool priced, CancellationToken ct)
    {
        if (sites.Count == 0) return [];
        Dictionary<string, StayLocationStateEntry> states = new(StringComparer.Ordinal);
        Dictionary<string, StayQuote> quotes = new(StringComparer.Ordinal);
        try
        {
            // Noon to noon, like the map of the posts: between a guest's departure (11:00) and the next arrival
            // (15:00). A free site too small for the party comes back blocked.
            SessionToUtcRequest noon = new() { Source = SessionTimeSource.Post };
            noon.Walls.Add(Noon(dates.Arrival));
            noon.Walls.Add(Noon(dates.Departure));
            SessionToUtcResponse bounds = await page.Client.SessionClock.ToUtcAsync(noon, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
            if (bounds.Instants.Count != 2) return null;
            StayLocationStatesRequest held = new()
            {
                Range = new StayRange { From = bounds.Instants[0], To = bounds.Instants[1], BookingUnit = StayBookingUnit.Night },
                PartySize = dates.Party,
                Locale = page.Culture.Name,
            };
            held.LocationIds.AddRange(sites.Select(s => s.LocationId));
            StayLocationStatesResponse read = await page.Client.Stay.ListLocationStatesAsync(held, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
            foreach (StayLocationStateEntry entry in read.Items) states[entry.LocationId] = entry;
            if (priced)
            {
                StayQuotesRequest asked = new() { Window = dates.Window, PartySize = dates.Party, Locale = page.Culture.Name };
                asked.LocationIds.AddRange(sites.Select(s => s.LocationId));
                StayQuotesResponse answer = await page.Client.Stay.QuoteStaysAsync(asked, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
                foreach (StayLocationQuote quoted in answer.Items) quotes[quoted.LocationId] = quoted.Quote;
            }
        }
        catch (RpcException)
        {
            return null;
        }
        CultureInfo shown = page.Culture;
        return [.. sites.Select(site =>
        {
            StayLocationStateEntry? read = states.GetValueOrDefault(site.LocationId);
            (StayLocationState state, bool bookable) = (read?.State ?? StayLocationState.Unspecified, read?.Bookable == true);
            if (quotes.GetValueOrDefault(site.LocationId) is not { } quote) return new SiteState(site, state, bookable, null);
            return new SiteState(site, state, bookable, quote is { Priceable: true, Total: { } total } ? SiteLanguage.Cents(total.Cents) : null,
                SiteRates.Refusal(site, quote, shown), SiteRates.Detail(quote));
        })];
    }

    /// <summary>Noon of the day, in the store's wall time, as the post converts it.</summary>
    private static string Noon(DateOnly day) => day.ToDateTime(new TimeOnly(12, 0)).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>
    /// State of the hall and sports courts hour by hour on <paramref name="day"/>, from <paramref name="firstHour"/>
    /// over <paramref name="hours"/> wall hours of the store, in one read; null when the post does not answer. The price of an hour of
    /// the places <paramref name="priced"/> (those with a rate table) is the engine's quote for that hour.
    /// </summary>
    public static async Task<HourStates?> HoursAsync(CampPost post, DateOnly day, int firstHour, int hours, IReadOnlyList<StayLocation> priced, CancellationToken ct)
    {
        if (post.Contract is not { } contract) return null;
        PageContract page = contract.In(SiteLanguage.Current);
        try
        {
            DateTime start = await contract.UtcOfAsync(day.ToDateTime(new TimeOnly(firstHour, 0)), ct).ConfigureAwait(false);
            StayStateSlotsResponse slots = await page.Client.Stay.ListLocationStateSlotsAsync(new StayStateSlotsRequest
            {
                Window = new StayWindow { StartsAt = Timestamp.FromDateTime(start), Hours = 1 },
                SlotCount = hours,
                Locale = page.Culture.Name,
            }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
            HourStates read = new(firstHour, slots.Slots);
            if (priced.Count == 0) return read;
            for (int slot = 0; slot < slots.Slots.Count; slot++)
            {
                if (!priced.Any(p => read.Bookable(p.LocationId, firstHour + slot))) continue;
                StayQuotesRequest asked = new() { Window = slots.Slots[slot].Window, Locale = page.Culture.Name };
                asked.LocationIds.AddRange(priced.Select(p => p.LocationId));
                read.Quoted(firstHour + slot, (await page.Client.Stay.QuoteStaysAsync(asked, cancellationToken: ct).ResponseAsync.ConfigureAwait(false)).Items);
            }
            return read;
        }
        catch (RpcException)
        {
            return null;
        }
    }

    /// <summary>
    /// Guiding in the page's language: positions and points of interest of the gps extension (<see cref="CampGuide"/>)
    /// and, for a signed-in camper, the sites where they stay; null when the post does not answer.
    /// </summary>
    public static async Task<GuestGuide?> GuideAsync(CampPost post, SitePlan plan, Guid? memberId, DateTime utcNow, CancellationToken ct)
    {
        if (post.Contract is not { } contract) return null;
        PageContract page = contract.In(SiteLanguage.Current);
        try
        {
            CampGuide guide = await CampGuide.LoadAsync(page.Client, plan, page.Culture, ct).ConfigureAwait(false);
            if (memberId is not { } member) return new GuestGuide(guide, []);
            List<string> mine = await GuestSitesAsync(page, member, utcNow, ct).ConfigureAwait(false);
            return new GuestGuide(guide, [.. mine.Select(id => guide.Find(CampGuide.KeyOf(id))).OfType<GuidePoint>()]);
        }
        catch (RpcException)
        {
            return null;
        }
    }

    /// <summary>
    /// Sites (by the night) where the camper stays, from yesterday to the day after tomorrow: those of their live stays
    /// (<c>StayService.ListStays</c>), once each.
    /// </summary>
    internal static async Task<List<string>> GuestSitesAsync(PageContract page, Guid memberId, DateTime utcNow, CancellationToken ct)
    {
        StayListResponse stays = await page.Client.Stay.ListStaysAsync(new StayListRequest
        {
            From = Timestamp.FromDateTime(DateTime.SpecifyKind(utcNow.AddDays(-1), DateTimeKind.Utc)),
            To = Timestamp.FromDateTime(DateTime.SpecifyKind(utcNow.AddDays(2), DateTimeKind.Utc)),
            MemberId = ContractIds.Text(memberId),
            Locale = page.Culture.Name,
        }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
        return [.. stays.Items
            .Where(s => s.Kind == "customer" && s.Live && s.BookingUnit == StayBookingUnit.Night)
            .Select(s => s.LocationId)
            .Distinct(StringComparer.Ordinal)];
    }
}
