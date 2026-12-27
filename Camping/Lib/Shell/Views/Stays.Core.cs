using System.Globalization;
using StillDeep.Examples.Camping.Common;
using StillDeep.Examples.Camping.Screen;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;
using Timestamp = Google.Protobuf.WellKnownTypes.Timestamp;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>
/// Every call the map, the arrivals and departures and the hall screens make to the POS core about stays
/// (<c>StayService</c>, and <c>SalesService</c> for what goes into the sale). No display code here, and no rule: states,
/// prices, dates and refusals come from the engine. A refusal comes back as an <c>RpcException</c>.
/// </summary>
public sealed class StaysCore(PostScreen screen, SaleCart cart, string locale)
{
    private SitePlan? _plan;

    /// <summary>The campground's plan, named in the post's language; the post keeps it, <paramref name="reload"/> reads it from the server again.</summary>
    public async Task<SitePlan> PlanAsync(bool reload = false)
    {
        if (_plan is null || reload)
        {
            _plan = new SitePlan(await screen.Client.Stay.GetLocationPlanAsync(new StayLocationPlanRequest { Locale = locale, Reload = reload }), locale);
        }
        return _plan;
    }

    /// <summary>The campground's day, at the post's clock.</summary>
    public DateTime Today => PostDays.Today(screen);

    /// <summary>Live stays and blockings from the midnight of <paramref name="from"/> to the one of <paramref name="to"/>, or those of one site.</summary>
    public async Task<IReadOnlyList<Stay>> ListAsync(DateTime from, DateTime to, string? locationId = null)
    {
        IReadOnlyList<Timestamp> bounds = await PostDays.InstantsAsync(screen, [from.Date, to.Date]);
        return (await screen.Client.Stay.ListStaysAsync(new StayListRequest
        {
            From = bounds[0],
            To = bounds[1],
            LocationId = locationId ?? string.Empty,
            Locale = locale,
        })).Items;
    }

    /// <summary>State of every site and place over the period, from noon to noon.</summary>
    public async Task<IReadOnlyDictionary<string, StayLocationStateEntry>> StatesAsync(DateTime arrival, DateTime departure)
    {
        IReadOnlyList<Timestamp> bounds = await PostDays.InstantsAsync(screen, [arrival.Date.AddHours(12), departure.Date.AddHours(12)]);
        StayLocationStatesResponse states = await screen.Client.Stay.ListLocationStatesAsync(new StayLocationStatesRequest
        {
            Range = new StayRange { From = bounds[0], To = bounds[1] },
            Locale = locale,
        });
        return states.Items.ToDictionary(s => s.LocationId, StringComparer.Ordinal);
    }

    /// <summary>State of the hall and the courts hour by hour, from one reading.</summary>
    public async Task<IReadOnlyList<StayStateSlot>> HoursAsync(DateTime day, int firstHour, int hours)
    {
        IReadOnlyList<Timestamp> start = await PostDays.InstantsAsync(screen, [day.Date.AddHours(firstHour)]);
        return (await screen.Client.Stay.ListLocationStateSlotsAsync(new StayStateSlotsRequest
        {
            Window = new StayWindow { StartsAt = start[0], Hours = 1 },
            SlotCount = hours,
            Locale = locale,
        })).Slots;
    }

    /// <summary>Price of a window on a location before taxes, its label, or why it does not sell.</summary>
    public async Task<StayQuote> QuoteAsync(string locationId, StayWindow window, int? people = null)
    {
        StayQuoteRequest request = new() { LocationId = locationId, Window = window, Locale = locale };
        if (people is { } count) request.PartySize = count;
        return await screen.Client.Stay.QuoteStayAsync(request);
    }

    /// <summary>Night window from the arrival day to the departure day.</summary>
    public static StayWindow Nights(DateTime arrival, DateTime departure) => new() { ArrivalDateIso = Iso(arrival), DepartureDateIso = Iso(departure) };

    /// <summary>Arrival of the guest (<c>stay.manage</c>).</summary>
    public async Task<Stay> CheckInAsync(string stayId)
        => (await screen.Client.Stay.CheckInStayAsync(new StayCheckInRequest { StayId = stayId })).Stay;

    /// <summary>
    /// Departure: the site is free (<c>stay</c>), or the account is not settled and nothing changed (<c>unsettled</c>).
    /// <paramref name="force"/> leaves anyway (<c>stay.checkout_unpaid</c>).
    /// </summary>
    public async Task<StayCheckOutResponse> CheckOutAsync(string stayId, bool force = false)
        => await screen.Client.Stay.CheckOutStayAsync(new StayCheckOutRequest { StayId = stayId, Force = force });

    /// <summary>Sites the engine finds free for what is left of the stay, large enough for its party, in the order of the plan.</summary>
    public async Task<IReadOnlyList<StayLocation>> MoveTargetsAsync(string stayId)
    {
        SitePlan plan = await PlanAsync();
        StayLocationStatesResponse states = await screen.Client.Stay.ListLocationStatesAsync(new StayLocationStatesRequest { MovingStayId = stayId, Locale = locale });
        return [.. states.Items.Where(s => s.Bookable).Select(s => plan.Find(s.LocationId)).OfType<StayLocation>()];
    }

    /// <summary>Moves the stay to another site; the price does not change.</summary>
    public async Task<Stay> MoveAsync(string stayId, string locationId)
        => (await screen.Client.Stay.MoveStayAsync(new StayMoveRequest { StayId = stayId, LocationId = locationId })).Stay;

    /// <summary>A stay goes into the sale: the engine prices it, words it and holds its nights or hours.</summary>
    public Task<CartResponse?> BookAsync(string locationId, StayWindow window, int? people = null)
        => cart.ChangeAsync((cartId, answers) =>
        {
            StayAddRequest request = new() { CartId = cartId, LocationId = locationId, Window = window, Answers = { answers } };
            if (people is { } count) request.PartySize = count;
            return screen.Client.Sales.AddStayAsync(request).ResponseAsync;
        }, create: true);

    /// <summary>More nights for a stay, up to the new departure day: one line in the sale.</summary>
    public Task<CartResponse?> ExtendAsync(string stayId, DateTime departure)
        => cart.ChangeAsync((cartId, answers) => screen.Client.Sales.ExtendStayAsync(
            new StayExtendRequest { CartId = cartId, StayId = stayId, NewDepartureDateIso = Iso(departure), Answers = { answers } }).ResponseAsync, create: true);

    /// <summary>Customer of the sale.</summary>
    public Task<CartResponse?> SetCustomerAsync(string memberId)
        => cart.ChangeAsync((cartId, answers) => screen.Client.Sales.AssociateMemberAsync(
            new AssociateMemberRequest { CartId = cartId, MemberId = memberId, Answers = { answers } }).ResponseAsync, create: true);

    /// <summary>Site of the sale: its occupant becomes the customer when the sale has none.</summary>
    public Task<CartResponse?> SetSiteAsync(string locationId)
        => cart.ChangeAsync((cartId, answers) => screen.Client.Sales.AttachLocationAsync(
            new AttachLocationRequest { CartId = cartId, LocationProductId = locationId, Answers = { answers } }).ResponseAsync, create: true);

    private static string Iso(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
