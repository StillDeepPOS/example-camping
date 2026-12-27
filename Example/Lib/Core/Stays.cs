using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using StillDeep.Intelligence.Contracts.V1;

namespace SimpleCamping.Core;

/// <summary>A square of the grid of sites: the price of the engine when the site can be booked for the nights asked, null otherwise.</summary>
public sealed record SiteSquare(StayLocation Site, StayQuote? Quote);

/// <summary>
/// The sites and the people on them: free sites for some dates, booking, arrivals, departures and more nights.
/// <para>
/// The engine knows the plan of the campground, who holds what, the arrival and departure times and the rates. It also says
/// what may be done with a stay right now (<c>Stay.can_check_in</c>, <c>can_check_out</c>, <c>can_extend</c>): no date is
/// compared here.
/// </para>
/// </summary>
public sealed class Stays(StillDeepPost post)
{
    /// <summary>Today, for the campground (<c>SessionClock.business_day</c>): never the date of the computer.</summary>
    public async Task<DateTime> TodayAsync()
    {
        SessionClock clock = await post.Client.SessionClock.GetClockAsync(new SessionClockRequest());
        return DateTime.ParseExact(clock.BusinessDay, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Midnight of these days, as instants given by the register in the campground's time zone (<c>SessionClockService.ToUtc</c>):
    /// a daylight-saving day lasts 23 or 25 hours, so 24 hours are never added here.
    /// </summary>
    public async Task<IReadOnlyList<Timestamp>> MidnightsAsync(params DateTime[] days)
    {
        SessionToUtcRequest request = new() { Source = SessionTimeSource.Post };
        request.Walls.AddRange(days.Select(day => day.Date.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)));
        return (await post.Client.SessionClock.ToUtcAsync(request)).Instants;
    }

    /// <summary>Stays of the guests from yesterday to tomorrow, by site (<c>StayService.ListStays</c>).</summary>
    public async Task<IReadOnlyList<Stay>> AroundTodayAsync()
    {
        DateTime today = await TodayAsync();
        IReadOnlyList<Timestamp> bounds = await MidnightsAsync(today.AddDays(-1), today.AddDays(2));
        StayListResponse stays = await post.Client.Stay.ListStaysAsync(new StayListRequest { From = bounds[0], To = bounds[1] });
        return [.. stays.Items.Where(s => s.Kind == "customer").OrderBy(s => s.LocationCode, StringComparer.CurrentCulture)];
    }

    /// <summary>Sites occupied right now, each with its occupant (<c>StayService.ListOccupiedLocations</c>).</summary>
    public async Task<IReadOnlyList<StayOccupiedLocation>> OccupiedAsync()
        => (await post.Client.Stay.ListOccupiedLocationsAsync(new StayOccupiedLocationsRequest())).Items;

    /// <summary>
    /// Every site sold by the night, in the order of the plan (<c>StayService.GetLocationPlan</c>). Those the engine says bookable
    /// for these nights and this party (<c>ListLocationStates</c>) carry their price (<c>QuoteStays</c>).
    /// </summary>
    public async Task<IReadOnlyList<SiteSquare>> GridAsync(DateTime arrival, DateTime departure, int people)
    {
        StayWindow nights = Nights(arrival, departure);
        StayLocationStatesResponse states = await post.Client.Stay.ListLocationStatesAsync(new StayLocationStatesRequest { Window = nights, PartySize = people });
        StayLocationPlan plan = await post.Client.Stay.GetLocationPlanAsync(new StayLocationPlanRequest());
        List<StayLocation> sites = [.. plan.Locations.Where(l => l.BookingUnit == StayBookingUnit.Night)];
        StayQuotesRequest asked = new() { Window = nights, PartySize = people };
        asked.LocationIds.AddRange(states.Items.Where(s => s.Bookable).Select(s => s.LocationId).Intersect(sites.Select(s => s.LocationId)));
        // Rates that do not sell these nights give no price: the site cannot be booked either.
        Dictionary<string, StayQuote> prices = asked.LocationIds.Count == 0 ? []
            : (await post.Client.Stay.QuoteStaysAsync(asked)).Items.Where(q => q.Quote.Priceable).ToDictionary(q => q.LocationId, q => q.Quote);
        return [.. sites.Select(site => new SiteSquare(site, prices.GetValueOrDefault(site.LocationId)))];
    }

    /// <summary>The stay goes into the sale (<c>SalesService.AddStay</c>): the engine prices it and holds its nights.</summary>
    public Task BookAsync(string locationId, DateTime arrival, DateTime departure, int people)
        => post.Sale.ChangeAsync((cartId, answers) => post.Client.Sales.AddStayAsync(new StayAddRequest
        {
            CartId = cartId,
            LocationId = locationId,
            Window = Nights(arrival, departure),
            PartySize = people,
            Answers = { answers },
        }).ResponseAsync, create: true);

    /// <summary>More nights for a stay, up to <paramref name="departure"/>: one line in the sale (<c>SalesService.ExtendStay</c>).</summary>
    public Task ExtendAsync(string stayId, DateTime departure)
        => post.Sale.ChangeAsync((cartId, answers) => post.Client.Sales.ExtendStayAsync(new StayExtendRequest
        {
            CartId = cartId,
            StayId = stayId,
            NewDepartureDateIso = Iso(departure),
            Answers = { answers },
        }).ResponseAsync, create: true);

    /// <summary>The guest arrives (<c>StayService.CheckInStay</c>).</summary>
    public Task CheckInAsync(string stayId) => post.Client.Stay.CheckInStayAsync(new StayCheckInRequest { StayId = stayId }).ResponseAsync;

    /// <summary>
    /// The guest leaves (<c>StayService.CheckOutStay</c>). When their account is not settled nothing changes, and the answer
    /// holds that account; null once they are gone.
    /// </summary>
    public async Task<BillingAccount?> CheckOutAsync(string stayId)
        => (await post.Client.Stay.CheckOutStayAsync(new StayCheckOutRequest { StayId = stayId })).Unsettled;

    /// <summary>Nights from an arrival day to a departure day; the engine adds the arrival and departure times of each site.</summary>
    internal static StayWindow Nights(DateTime arrival, DateTime departure) => new() { ArrivalDateIso = Iso(arrival), DepartureDateIso = Iso(departure) };

    private static string Iso(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
