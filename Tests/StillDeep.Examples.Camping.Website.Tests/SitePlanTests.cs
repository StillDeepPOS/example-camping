using System.Globalization;
using StillDeep.Examples.Camping.Common;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Website.Tests;

/// <summary>
/// Campground map and rate texts on the map of the contract (<see cref="SitePlan"/>, <see cref="SiteRates"/>): tree, zones by
/// code, drawing and facts read from the attributes, « From » rates of the table, and for a window what the engine returns
/// (rates picked, refusal). The map already comes in the language of the screen: nothing is translated or computed here.
/// </summary>
public sealed class SitePlanTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-CA");

    private static Money Cents(long cents) => new() { Cents = cents, CurrencyCode = "CAD" };

    private static StayPriceTier Tier(string label, long cents, string unit, int count) => new()
    {
        TierId = label,
        Label = label,
        Amount = Cents(cents),
        DurationUnit = unit,
        DurationCount = count,
    };

    /// <summary>The campground, two zones (A-10 after A-2) and the amenities; a site priced by rates, a cabin, the hall.</summary>
    private static SitePlan Plan()
    {
        StayLocation site = new()
        {
            LocationId = "3", Name = "Site A-2", Code = "A-2", DisplayName = "Site A-2", ParentId = "2", BookingUnit = StayBookingUnit.Night,
            Capacity = 6, PricedByTiers = true,
            AttributesJson = """{"map":{"x":40,"y":60,"w":100,"h":80},"services":"30 A, water","length_ft":45,"lakefront":true,"pets":true}""",
        };
        site.PriceTiers.Add(Tier("Weeknight, low season", 4600, "day", 1));
        site.PriceTiers.Add(Tier("Weekend package", 9200, "day", 2));
        site.PriceTiers.Add(Tier("Saturday night", 5200, "day", 1));
        return new SitePlan(new StayLocationPlan
        {
            TimeZone = "America/Toronto",
            Locations =
            {
                new StayLocation { LocationId = "1", Name = "Campground map", AttributesJson = """{"map":{"lake":"M 0 0 H 10","entrance":{"x":500,"y":650,"label":"Front desk"}}}""" },
                new StayLocation { LocationId = "5", Name = "Amenities", Code = "E", ParentId = "1" },
                new StayLocation { LocationId = "2", Name = "Lakeside", Code = "A", ParentId = "1", AttributesJson = """{"map":{"area":{"x":40,"y":60,"w":280,"h":168},"roads":["M 0 300 H 1000"]}}""" },
                site,
                new StayLocation { LocationId = "4", Name = "Site A-10", Code = "A-10", ParentId = "2", BookingUnit = StayBookingUnit.Night, UnitPrice = Cents(7200) },
                new StayLocation { LocationId = "30", Name = "Main hall", Code = "SALLE", ParentId = "5", BookingUnit = StayBookingUnit.Hour, UnitPrice = Cents(4500) },
                new StayLocation { LocationId = "31", Name = "Volleyball court", Code = "VB", ParentId = "5", BookingUnit = StayBookingUnit.Hour, UnitPrice = Cents(0), RequiresStay = true },
            },
        }, "en-CA");
    }

    [Fact]
    public void The_tree_of_the_campground_reads_by_code()
    {
        SitePlan plan = Plan();

        Assert.Equal("Campground map", plan.Root!.Name);
        Assert.Equal(["Lakeside", "Amenities"], plan.Zones.Select(z => z.Name));
        Assert.Equal(["A-2", "A-10"], plan.Children("2").Select(SitePlan.CodeOf));
        Assert.Equal(["3", "4"], plan.Sites.Select(s => s.LocationId).Order(StringComparer.Ordinal));
        Assert.Equal(["30", "31"], plan.Facilities.Select(s => s.LocationId));
        Assert.Equal(4, plan.Bookable.Count());
        Assert.Equal("Lakeside", plan.ZoneOf(plan.Find("3")!)!.Name);
        Assert.Null(plan.Find("99"));
        Assert.True(plan.IsIn("en-CA"));
        Assert.False(plan.IsIn("fr-CA"));
        Assert.Equal("Campground map", SitePlan.CodeOf(plan.Root));
    }

    /// <summary>Drawing and facts come from the attributes, as the map of the register reads them.</summary>
    [Fact]
    public void Drawing_and_facts_come_from_the_attributes()
    {
        SitePlan plan = Plan();
        StayLocation site = plan.Find("3")!;

        Assert.Equal(new MapBox(40, 60, 100, 80), SitePlan.Box(site));
        Assert.Null(SitePlan.Box(plan.Find("4")!));
        PlanSite placed = Assert.Single(plan.SitesOf(plan.Find("2")!));
        Assert.Equal("3", placed.Site.LocationId);
        Assert.Equal(200m, plan.HeightOf(plan.Find("2")!));
        MapDrawing camp = SitePlan.Drawing(plan.Root!);
        Assert.Equal("M 0 0 H 10", camp.Lake);
        Assert.Equal("Front desk", camp.Entrance!.Label);
        PlanZone lakeside = plan.Cards()[0];
        Assert.Equal(new MapBox(40, 60, 280, 168), lakeside.Area);
        Assert.Equal(["M 0 300 H 1000"], lakeside.Alleys);
        Assert.Equal(new MapBox(40, 60, 280, 168).X + 2, lakeside.Label.X);
        Assert.Equal("30 A, water · 45 ft · lakefront · pets allowed · 6 people max.", SitePlan.Summary(site, English));
        Assert.Equal("30 A, water · 45 pi · bord de l'eau · animaux permis · 6 pers. max.", SitePlan.Summary(site));
    }

    [Fact]
    public void Rates_show_the_grid_of_a_location()
    {
        SitePlan plan = Plan();

        // A rate table has no single price: only the engine's quote for the dates says one.
        Assert.Null(SiteRates.Rate(plan.Find("3")!, English));
        Assert.Equal("$72.00 / night", SiteRates.Rate(plan.Find("4")!, English));
        Assert.Equal("$45.00 / h", SiteRates.Hourly(plan.Find("30")!, English));
        Assert.Equal("Gratuit, campeurs", SiteRates.Hourly(plan.Find("31")!));
        StayLocation monthly = new() { BookingUnit = StayBookingUnit.Night, PricedByTiers = true };
        monthly.PriceTiers.Add(Tier("Month", 65000, "month", 1));
        Assert.Null(SiteRates.Rate(monthly, English));
        Assert.Equal("As per the rates", SiteRates.Hourly(new StayLocation { BookingUnit = StayBookingUnit.Hour, PricedByTiers = true }, English));
        Assert.Null(SiteRates.Rate(new StayLocation { BookingUnit = StayBookingUnit.Night }));
        Assert.Equal("Free, per hour", SiteRates.Rate(plan.Find("31")!, English));
    }

    /// <summary>For a window: the rates the engine picks, or why it does not sell it; nothing when it does.</summary>
    [Fact]
    public void A_window_says_what_the_engine_quoted()
    {
        SitePlan plan = Plan();
        StayLocation site = plan.Find("3")!;
        StayQuote sold = new() { Priceable = true, Total = Cents(18400) };
        sold.Picks.Add(new StayQuotePick { Label = "Weekend package", Amount = Cents(9200) });
        sold.Picks.Add(new StayQuotePick { Label = "Weeknight, low season", Amount = Cents(4600) });
        sold.Picks.Add(new StayQuotePick { Label = "Weeknight, low season", Amount = Cents(4600) });
        StayQuote refused = new() { Priceable = false, RefusalCode = "stay_not_priceable" };

        Assert.Equal("Weekend package + 2 × Weeknight, low season", SiteRates.Detail(sold));
        Assert.Null(SiteRates.Refusal(site, sold, English));
        Assert.Null(SiteRates.Detail(refused));
        Assert.Equal("No rate covers exactly these dates: try other dates.", SiteRates.Refusal(site, refused, English));
        Assert.Equal("Aucun tarif ne couvre exactement ces dates : essayez d'autres dates.", SiteRates.Refusal(site, refused));
        StayLocation monthly = new() { BookingUnit = StayBookingUnit.Night, PricedByTiers = true };
        monthly.PriceTiers.Add(Tier("Month", 65000, "month", 1));
        Assert.Equal("Ce terrain se loue au mois au minimum, ou pour la saison complète.", SiteRates.Refusal(monthly, refused));
        Assert.Null(SiteRates.Refusal(plan.Find("4")!, refused));
    }

    /// <summary>
    /// A location without width or height on its map takes the default box (90 x 80); shade and tents only are said; the
    /// arrival and departure times read as the contract writes them.
    /// </summary>
    [Fact]
    public void A_location_reads_its_defaults_and_its_hours()
    {
        const string attributes = """{"map":{"x":40,"y":60},"services":"15 A","shade":true,"tent_only":true}""";
        StayLocation location = new() { LocationId = "3", Capacity = 4, AttributesJson = attributes, CheckInTime = "15:00", CheckOutTime = "11:00" };

        Assert.Equal(new MapBox(40, 60, 90, 80), SitePlan.Box(location));
        Assert.Equal("15 A · shaded · tents only · 4 people max.", SitePlan.Summary(location, English));
        Assert.Equal(new TimeOnly(15, 0), SitePlan.TimeOf(location.CheckInTime));
        Assert.Equal(new TimeOnly(11, 0), SitePlan.TimeOf(location.CheckOutTime));
        Assert.Null(SitePlan.TimeOf(string.Empty));
        Assert.Null(SitePlan.TimeOf("15 h"));
    }
}
