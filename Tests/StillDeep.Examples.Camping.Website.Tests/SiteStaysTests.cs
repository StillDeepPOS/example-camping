using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StillDeep.Examples.Camping.Common;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Examples.Camping.Website.Site;

namespace StillDeep.Examples.Camping.Website.Tests;

/// <summary>
/// Stays on the booking website, through the contract of its post (simulated link): map in the language of the page and kept,
/// noon-to-noon state and price of the sites for dates, grid of the hall and courts, guidance. No page is rendered.
/// </summary>
public sealed class SiteStaysTests
{
    private const string MemberText = "019a0000-0000-7000-8000-00000000a001";
    private static readonly Guid MemberId = Guid.Parse(MemberText, CultureInfo.InvariantCulture);

    private static Money Cents(long cents) => new() { Cents = cents, CurrencyCode = "CAD" };

    private static RpcException Refused(StatusCode status, string code)
        => new(new Status(status, "Text of the call."), new Metadata { { Refusal.FailureCodeTrailer, code } });

    /// <summary>The website's post: refusal texts, Toronto time zone, link online.</summary>
    private static FakeLink Site()
        => new FakeLink()
            .Reply<HostListRefusalTextsRequest, HostListRefusalTextsResponse>(request => new HostListRefusalTextsResponse { Locale = request.Locale, Version = "1" })
            .Reply<SessionClockRequest, SessionClock>(_ => new SessionClock { ZonesKnown = true, ServerZone = "America/Toronto" })
            .Reply<SessionZoneRulesRequest, SessionZoneRulesResponse>(_ => new SessionZoneRulesResponse
            {
                Rules = { new SessionZoneRules { Zone = "America/Toronto", FirstUtcOffsetSeconds = -18000, Fingerprint = "t" } },
            })
            .Reply<GetSyncStatusRequest, SyncStatus>(_ => new SyncStatus { Link = HostLinkState.Online });

    private static async Task<CampPost> OpenAsync(FakeLink link)
    {
        CampPost post = new(Options.Create(new CampOptions()), NullLogger<CampPost>.Instance);
        await post.OpenContractAsync(link, CancellationToken.None);
        return post;
    }

    private static async Task CloseAsync(CampPost post)
    {
        await post.StopAsync(CancellationToken.None);
        post.Dispose();
    }

    /// <summary>
    /// The campground, zone A (three sites placed on its map, the first priced by rates, the last for two people) and the
    /// amenities with the hall; names in the language asked.
    /// </summary>
    private static StayLocationPlan Plan(string locale)
    {
        bool english = locale == "en-CA";
        StayLocation tiered = Lot("3", "A-1", english ? "Site A-1" : "Terrain A-1", 100, 100, 6);
        tiered.PricedByTiers = true;
        tiered.PriceTiers.Add(new StayPriceTier { TierId = "7", Label = "Weeknight, low season", Amount = Cents(4600), DurationUnit = "day", DurationCount = 1 });
        StayLocation small = Lot("5", "A-3", english ? "Site A-3" : "Terrain A-3", 100, 300, 2);
        small.PricedByTiers = true;
        small.PriceTiers.Add(new StayPriceTier { TierId = "8", Label = "Weeknight, low season", Amount = Cents(3900), DurationUnit = "day", DurationCount = 1 });
        return new StayLocationPlan
        {
            TimeZone = "America/Toronto",
            Locations =
            {
                new StayLocation { LocationId = "1", Name = english ? "Campground map" : "Plan du camping" },
                new StayLocation
                {
                    LocationId = "2", Code = "A", ParentId = "1", Name = english ? "Lakeside" : "Bord du lac",
                    AttributesJson = """{"map":{"area":{"x":40,"y":60,"w":280,"h":168}}}""",
                },
                tiered,
                Lot("4", "A-2", english ? "Site A-2" : "Terrain A-2", 400, 100, 6),
                small,
                new StayLocation { LocationId = "9", Code = "E", ParentId = "1", Name = english ? "Amenities" : "Services" },
                new StayLocation
                {
                    LocationId = "30", Code = "SALLE", ParentId = "9", Name = english ? "Main hall" : "Grande salle", BookingUnit = StayBookingUnit.Hour,
                    UnitPrice = Cents(4500),
                },
            },
        };
    }

    private static StayLocation Lot(string id, string code, string name, int x, int y, int capacity) => new()
    {
        LocationId = id,
        Code = code,
        Name = name,
        DisplayName = $"{code} {name}",
        ParentId = "2",
        BookingUnit = StayBookingUnit.Night,
        Capacity = capacity,
        CheckInTime = "15:00",
        CheckOutTime = "11:00",
        AttributesJson = string.Create(CultureInfo.InvariantCulture, $"{{\"map\":{{\"x\":{x},\"y\":{y},\"w\":90,\"h\":80}}}}"),
    };

    /// <summary>The map reads in the language of the page and is kept; the refresh of each minute reads the post again, then both languages.</summary>
    [Fact]
    public async Task The_plan_is_read_in_the_language_of_the_page_and_keptAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.English;
        FakeLink link = Site().Reply<StayLocationPlanRequest, StayLocationPlan>(request => Plan(request.Locale.Length > 0 ? request.Locale : "fr-CA"));
        CampPost post = await OpenAsync(link);
        try
        {
            SitePlan plan = Assert.IsType<SitePlan>(await post.ShownPlanAsync(CancellationToken.None));
            SitePlan again = Assert.IsType<SitePlan>(await post.ShownPlanAsync(CancellationToken.None));

            Assert.Same(plan, again);
            Assert.True(plan.IsIn("en-CA"));
            Assert.Equal("Campground map", plan.Root!.Name);
            Assert.Equal(["Lakeside", "Amenities"], plan.Zones.Select(z => z.Name));
            Assert.Equal("en-CA", Assert.Single(link.Requests<StayLocationPlanRequest>()).Locale);

            await post.Contract!.ReloadPlanAsync(CancellationToken.None);

            Assert.Equal([(true, ""), (false, "fr-CA"), (false, "en-CA")], link.Requests<StayLocationPlanRequest>().Skip(1).Select(r => (r.Reload, r.Locale)));
            Assert.Equal("Plan du camping", post.Contract.French.Plan!.Root!.Name);
            Assert.NotSame(plan, await post.ShownPlanAsync(CancellationToken.None));
        }
        finally
        {
            await CloseAsync(post);
        }
    }

    [Fact]
    public async Task A_post_that_does_not_answer_shows_no_planAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = Site().Reply<StayLocationPlanRequest, StayLocationPlan>(_ => throw Refused(StatusCode.Unavailable, "server_unreachable"));
        CampPost post = await OpenAsync(link);
        try
        {
            Assert.Null(await post.ShownPlanAsync(CancellationToken.None));
            await Assert.ThrowsAsync<RpcException>(() => post.Contract!.ReloadPlanAsync(CancellationToken.None));
            Assert.Null(await Availability.HoursAsync(post, new DateOnly(2026, 11, 14), 8, 15, [], CancellationToken.None));
        }
        finally
        {
            await CloseAsync(post);
        }
    }

    /// <summary>
    /// Sites of a zone for dates: the noon-to-noon state in store time (a site too small for the group comes blocked by the
    /// engine), the price, the rates picked and the refusal as the engine returns them, with one read of the states and one of
    /// the prices.
    /// </summary>
    [Fact]
    public async Task Sites_show_their_state_and_the_price_the_engine_quotesAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.English;
        bool unread = false;
        FakeLink link = Site()
            .Reply<SessionToUtcRequest, SessionToUtcResponse>(request =>
            {
                SessionToUtcResponse answer = new() { Zone = "America/Toronto" };
                answer.Instants.AddRange(request.Walls.Select(w => Timestamp.FromDateTime(
                    DateTime.SpecifyKind(DateTime.ParseExact(w, "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture).AddHours(5), DateTimeKind.Utc))));
                return answer;
            })
            .Reply<StayLocationStatesRequest, StayLocationStatesResponse>(_ => unread
                ? throw Refused(StatusCode.Unavailable, "server_unreachable")
                : new StayLocationStatesResponse
                {
                    Items =
                    {
                        new StayLocationStateEntry { LocationId = "3", State = StayLocationState.Free, Bookable = true },
                        new StayLocationStateEntry { LocationId = "4", State = StayLocationState.Booked },
                        new StayLocationStateEntry { LocationId = "5", State = StayLocationState.Blocked },
                    },
                })
            .Reply<StayQuotesRequest, StayQuotesResponse>(_ =>
        {
            StayQuote quoted = new() { Priceable = true, Total = Cents(13800), Units = 3 };
            quoted.Picks.Add(new StayQuotePick { Label = "Weekend package", Amount = Cents(9200) });
            quoted.Picks.Add(new StayQuotePick { Label = "Weeknight, low season", Amount = Cents(2300) });
            quoted.Picks.Add(new StayQuotePick { Label = "Weeknight, low season", Amount = Cents(2300) });
            return new StayQuotesResponse
            {
                Items =
                {
                    new StayLocationQuote { LocationId = "3", Quote = quoted },
                    new StayLocationQuote { LocationId = "4", Quote = new StayQuote { Priceable = true, Total = Cents(21600), Units = 3 } },
                    new StayLocationQuote { LocationId = "5", Quote = new StayQuote { Priceable = false, RefusalCode = "stay_not_priceable" } },
                },
            };
        });
        CampPost post = await OpenAsync(link);
        try
        {
            SitePlan plan = new(Plan("en-CA"), "en-CA");
            StayDates dates = new(new DateOnly(2026, 11, 14), new DateOnly(2026, 11, 17), 4);

            IReadOnlyList<SiteState>? states = await Availability.NightsAsync(post.Contract!.English, [.. plan.Children("2")], dates, priced: true, CancellationToken.None);

            Assert.NotNull(states);

            SessionToUtcRequest noon = Assert.Single(link.Requests<SessionToUtcRequest>());
            Assert.Equal(["2026-11-14T12:00:00", "2026-11-17T12:00:00"], noon.Walls);
            Assert.Equal(SessionTimeSource.Post, noon.Source);
            StayLocationStatesRequest held = Assert.Single(link.Requests<StayLocationStatesRequest>());
            Assert.Equal(["3", "4", "5"], held.LocationIds);
            Assert.Equal((Timestamp.FromDateTime(new DateTime(2026, 11, 14, 17, 0, 0, DateTimeKind.Utc)), Timestamp.FromDateTime(new DateTime(2026, 11, 17, 17, 0, 0, DateTimeKind.Utc))),
                (held.Range.From, held.Range.To));
            Assert.Equal(StayBookingUnit.Night, held.Range.BookingUnit);
            Assert.Null(held.Window);
            Assert.Equal((4, "en-CA"), (held.PartySize, held.Locale));
            Assert.Equal(
                [("3", StayLocationState.Free, "$138.00"), ("4", StayLocationState.Booked, "$216.00"), ("5", StayLocationState.Blocked, null)],
                states.Select(s => (s.Site.LocationId, s.State, s.Price)));
            Assert.Equal("Weekend package + 2 × Weeknight, low season", states[0].Detail);
            Assert.Null(states[0].Refusal);
            Assert.Equal("No rate covers exactly these dates: try other dates.", states[2].Refusal);
            StayQuotesRequest quote = Assert.Single(link.Requests<StayQuotesRequest>());
            Assert.Equal(("2026-11-14", "2026-11-17", 4, "en-CA"), (quote.Window.ArrivalDateIso, quote.Window.DepartureDateIso, quote.PartySize, quote.Locale));
            Assert.Equal(["3", "4", "5"], quote.LocationIds);
            Assert.Equal("en-CA", link.HeadersOf<StayQuotesRequest>().GetValue(IntelligenceClient.DisplayLocaleHeader));

            // The campground map shows the states only: no price is read.
            IReadOnlyList<SiteState>? shown = await Availability.NightsAsync(post.Contract.English, [.. plan.Sites], dates, priced: false, CancellationToken.None);
            Assert.All(shown!, s => Assert.Null(s.Price));
            Assert.Single(link.Requests<StayQuotesRequest>());

            // A post that does not read the states: nothing to show, no price read.
            unread = true;
            Assert.Null(await Availability.NightsAsync(post.Contract.English, [.. plan.Sites], dates, priced: true, CancellationToken.None));
            Assert.Single(link.Requests<StayQuotesRequest>());
        }
        finally
        {
            await CloseAsync(post);
        }
    }

    /// <summary>The hall and the courts: one grid of the day, hour by hour, in a single read of the engine.</summary>
    [Fact]
    public async Task The_hall_and_courts_read_one_grid_of_the_dayAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        DateTime eight = new(2026, 11, 14, 13, 0, 0, DateTimeKind.Utc);
        FakeLink link = Site()
            .Reply<SessionToUtcRequest, SessionToUtcResponse>(_ => new SessionToUtcResponse { Instants = { Timestamp.FromDateTime(eight) } })
            .Reply<StayStateSlotsRequest, StayStateSlotsResponse>(_ => new StayStateSlotsResponse
            {
                Slots =
                {
                    new StayStateSlot
                    {
                        Items =
                        {
                            new StayLocationStateEntry { LocationId = "30", State = StayLocationState.Free, Bookable = true },
                            new StayLocationStateEntry { LocationId = "31", State = StayLocationState.Free, Held = true },
                        },
                    },
                    new StayStateSlot { Items = { new StayLocationStateEntry { LocationId = "30", State = StayLocationState.InHouse } } },
                },
            });
        CampPost post = await OpenAsync(link);
        try
        {
            HourStates hours = Assert.IsType<HourStates>(await Availability.HoursAsync(post, new DateOnly(2026, 11, 14), 8, 15, [], CancellationToken.None));

            Assert.True(hours.Bookable("30", 8));
            Assert.False(hours.Bookable("31", 8));
            Assert.False(hours.Bookable("30", 9));
            Assert.False(hours.Bookable("30", 10));
            SessionToUtcRequest wall = Assert.Single(link.Requests<SessionToUtcRequest>());
            Assert.Equal(["2026-11-14T08:00:00"], wall.Walls);
            StayStateSlotsRequest grid = Assert.Single(link.Requests<StayStateSlotsRequest>());
            Assert.Equal((eight, 1, 15, "fr-CA"), (grid.Window.StartsAt.ToDateTime(), grid.Window.Hours, grid.SlotCount, grid.Locale));
        }
        finally
        {
            await CloseAsync(post);
        }
    }

    /// <summary>A place with a rate table: the engine prices each hour it still sells; an hour it does not sell asks for no price.</summary>
    [Fact]
    public async Task A_court_with_a_rate_table_shows_the_price_of_each_hourAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = Site()
            .Reply<SessionToUtcRequest, SessionToUtcResponse>(_ => new SessionToUtcResponse { Instants = { Timestamp.FromDateTime(new DateTime(2026, 11, 14, 13, 0, 0, DateTimeKind.Utc)) } })
            .Reply<StayStateSlotsRequest, StayStateSlotsResponse>(_ => new StayStateSlotsResponse
            {
                Slots =
                {
                    new StayStateSlot { Window = new StayWindow { Hours = 1 }, Items = { new StayLocationStateEntry { LocationId = "30", State = StayLocationState.InHouse } } },
                    new StayStateSlot { Window = new StayWindow { Hours = 1 }, Items = { new StayLocationStateEntry { LocationId = "30", Bookable = true } } },
                },
            })
            .Reply<StayQuotesRequest, StayQuotesResponse>(_ => new StayQuotesResponse
            {
                Items = { new StayLocationQuote { LocationId = "30", Quote = new StayQuote { Priceable = true, Total = new Money { Cents = 3000 } } } },
            });
        CampPost post = await OpenAsync(link);
        try
        {
            StayLocation court = new() { LocationId = "30", BookingUnit = StayBookingUnit.Hour, PricedByTiers = true };
            HourStates hours = Assert.IsType<HourStates>(await Availability.HoursAsync(post, new DateOnly(2026, 11, 14), 8, 2, [court], CancellationToken.None));

            Assert.Null(hours.Price("30", 8));
            Assert.Equal(3000, hours.Price("30", 9)?.Cents);
            Assert.Equal(["30"], Assert.Single(link.Requests<StayQuotesRequest>()).LocationIds);
        }
        finally
        {
            await CloseAsync(post);
        }
    }

    /// <summary>Dates of the address: missing, tonight for two; impossible, the page says which part instead of showing other dates in silence.</summary>
    [Theory]
    [InlineData(null, null, null, "2026-11-14", "2026-11-15", 2, null)]
    [InlineData("2026-11-20", "2026-11-22", "4", "2026-11-20", "2026-11-22", 4, null)]
    [InlineData("2026-11-20", null, null, "2026-11-20", "2026-11-21", 2, null)]
    [InlineData("2026-11-13", "2026-11-16", "4", "2026-11-14", "2026-11-16", 4, "dates_invalid")]
    [InlineData("2026-11-20", "2026-11-20", "2", "2026-11-20", "2026-11-21", 2, "dates_invalid")]
    [InlineData("9999-12-31", null, null, "2026-11-14", "2026-11-15", 2, "dates_invalid")]
    [InlineData("tomorrow", null, null, "2026-11-14", "2026-11-15", 2, "dates_invalid")]
    [InlineData(null, null, "abc", "2026-11-14", "2026-11-15", 2, "party_invalid")]
    [InlineData(null, null, "0", "2026-11-14", "2026-11-15", 2, "party_invalid")]
    [InlineData(null, null, "99999999999", "2026-11-14", "2026-11-15", 2, "party_invalid")]
    public void The_dates_of_the_address_say_what_is_wrong(string? arrival, string? departure, string? party, string from, string to, int people, string? problem)
    {
        StayDates dates = StayDates.Read(arrival, departure, party, new DateOnly(2026, 11, 14));

        Assert.Equal((from, to, people, problem), (dates.Arrival.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), dates.Departure.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), dates.Party, dates.Problem));
    }

    /// <summary>
    /// Guidance: positions of the sites and points of interest of the gps extension read through the contract (one hidden from
    /// guests), named in the language of the page; the site where the signed-in guest stays, from their live nightly stays.
    /// </summary>
    [Fact]
    public async Task The_guide_places_the_points_of_interest_and_the_site_of_the_guestAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.English;
        DateTime now = new(2026, 11, 14, 17, 0, 0, DateTimeKind.Utc);
        FakeLink link = Site()
            .Reply<ListDocumentsRequest, ListDocumentsResponse>(request => request.TypeCode == "gps.position"
                ? new ListDocumentsResponse
                {
                    Documents =
                    {
                        Position("3", "46.0000", "-74.0000"),
                        Position("4", "46.0000", "-73.9960"),
                        Position("5", "45.9975", "-74.0000"),
                    },
                }
                : new ListDocumentsResponse
                {
                    Documents =
                    {
                        Place("019a0000-0000-7000-8000-0000000c0001", "Plage", "Beach", "beach", hidden: false),
                        Place("019a0000-0000-7000-8000-0000000c0002", "Remise", "Shed", "other", hidden: true),
                    },
                })
            .Reply<StayListRequest, StayListResponse>(_ => new StayListResponse
            {
                Items =
                {
                    new Stay { LocationId = "3", Kind = "customer", Live = true, BookingUnit = StayBookingUnit.Night },
                    new Stay { LocationId = "4", Kind = "maintenance", Live = true, BookingUnit = StayBookingUnit.Night },
                    new Stay { LocationId = "5", Kind = "customer", Live = false, BookingUnit = StayBookingUnit.Night },
                    new Stay { LocationId = "30", Kind = "customer", Live = true, BookingUnit = StayBookingUnit.Hour },
                },
            });
        CampPost post = await OpenAsync(link);
        try
        {
            SitePlan plan = new(Plan("en-CA"), "en-CA");

            GuestGuide read = Assert.IsType<GuestGuide>(await Availability.GuideAsync(post, plan, MemberId, now, CancellationToken.None));

            GuidePoint beach = Assert.Single(read.Guide.Places);
            Assert.Equal(("lieu-019a00000000700080000000000c0001", "Beach", "beach"), (beach.Key, beach.Label, beach.Kind));
            Assert.Equal(["terrain-3", "terrain-4", "terrain-5"], read.Guide.Sites.Select(s => s.Key));
            Assert.All(read.Guide.Sites, s => Assert.NotNull(s.Position));
            GuidePoint mine = Assert.Single(read.Mine);
            Assert.Equal(("terrain-3", "A-1 Site A-1", "3"), (mine.Key, mine.Label, mine.LocationId));
            Assert.NotNull(read.Guide.Projection);
            Assert.True(read.Guide.Walk(mine, beach)!.Meters > 0);
            Assert.All(link.Requests<ListDocumentsRequest>(), r => Assert.Equal((500, 0), (r.Limit, r.Offset)));
            Assert.Equal(["gps.position", "gps.place"], link.Requests<ListDocumentsRequest>().Select(r => r.TypeCode));
            StayListRequest stays = Assert.Single(link.Requests<StayListRequest>());
            Assert.Equal((MemberText, now.AddDays(-1), now.AddDays(2)), (stays.MemberId, stays.From.ToDateTime(), stays.To.ToDateTime()));

            GuestGuide visitor = Assert.IsType<GuestGuide>(await Availability.GuideAsync(post, plan, null, now, CancellationToken.None));
            Assert.Empty(visitor.Mine);
            Assert.Single(link.Requests<StayListRequest>());
        }
        finally
        {
            await CloseAsync(post);
        }
    }

    private static Document Position(string productId, string latitude, string longitude) => new()
    {
        DocumentId = Guid.CreateVersion7().ToString("D", CultureInfo.InvariantCulture),
        TypeCode = "gps.position",
        ProductId = productId,
        ValuesJson = "{\"position\":{\"lat\":" + latitude + ",\"lon\":" + longitude + "}}",
    };

    private static Document Place(string id, string french, string english, string kind, bool hidden)
    {
        Document place = new()
        {
            DocumentId = id,
            TypeCode = "gps.place",
            Label = french,
            ValuesJson = $$"""{"name":{"fr":"{{french}}","en":"{{english}}"},"kind":"{{kind}}","position":{"lat":45.9990,"lon":-73.9980},"hidden":{{(hidden ? "true" : "false")}}}""",
        };
        place.Labels.Add("fr", french);
        place.Labels.Add("en", english);
        return place;
    }
}
