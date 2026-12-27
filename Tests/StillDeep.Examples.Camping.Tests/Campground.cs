using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Tests;

/// <summary>
/// A small campground behind the simulated link: two zones of sites, a hall and a court, guests who arrive, leave and stay.
/// What the engine derives (state, standing, gestures it would accept) is given here as the contract carries it.
/// </summary>
internal static class Campground
{
    public const string Marie = "019a0000-0000-7000-8000-0000000f0001";
    public const string Arriving = "019a0000-0000-7000-8000-0000000e0001";
    public const string Leaving = "019a0000-0000-7000-8000-0000000e0002";
    public const string CartId = "019a0000-0000-7000-8000-0000000c0001";

    /// <summary>Friday 2026-07-17, noon in Toronto (Eastern Standard Time all year in this bench).</summary>
    private static readonly DateTime s_now = new(2026, 7, 17, 17, 0, 0, DateTimeKind.Utc);

    private static readonly SessionState s_signedIn = new()
    {
        User = new UserSummary { UserId = "12", Login = "accueil1", DisplayName = "Camille Accueil" },
        Shift = new Shift { ShiftId = "019a0000-0000-7000-8000-0000000b0001", Status = ShiftStatus.Open },
        Permissions = { "*" },
    };

    /// <summary>The campground open, an employee signed in, their shift open.</summary>
    public static PostScreenTests.FakeLink Open()
    {
        Cart cart = new() { CartId = CartId, Status = CartStatus.Open };
        return PostScreenTests.Post("Camping StillDeep")
            .Reply<SessionGetRequest, SessionState>(_ => s_signedIn)
            .Reply<GetSyncStatusRequest, SyncStatus>(_ => new SyncStatus { Link = HostLinkState.Online })
            .Reply<SessionClockRequest, SessionClock>(_ => new SessionClock
            {
                ZonesKnown = true,
                ServerZone = "America/Toronto",
                PostZone = "America/Toronto",
                BusinessDay = "2026-07-17",
                UtcNow = Timestamp.FromDateTime(s_now),
                MachineOffsetKnown = true,
                MachineOffsetMs = (long)(s_now - DateTime.UtcNow).TotalMilliseconds,
            })
            .Reply<SessionToUtcRequest, SessionToUtcResponse>(request =>
            {
                SessionToUtcResponse instants = new();
                instants.Instants.AddRange(request.Walls.Select(w => At(DateTime.Parse(w, CultureInfo.InvariantCulture))));
                return instants;
            })
            .Reply<StayLocationPlanRequest, StayLocationPlan>(request => Plan(request.Locale == "en-CA"))
            .Reply<StayLocationStatesRequest, StayLocationStatesResponse>(_ => States())
            .Reply<StayStateSlotsRequest, StayStateSlotsResponse>(Slots)
            .Reply<StayListRequest, StayListResponse>(request =>
            {
                StayListResponse list = new();
                list.Items.AddRange(Stays().Where(s => request.LocationId.Length == 0 || s.LocationId == request.LocationId));
                return list;
            })
            .Reply<StayQuoteRequest, StayQuote>(request => request.LocationId == "13"
                ? new StayQuote { Priceable = false, RefusalCode = "stay_not_priceable" }
                : new StayQuote
                {
                    Priceable = true,
                    Total = new Money { Cents = request.Window.StartsAt is null ? 7200 : 4500 * request.Window.Hours },
                    WindowLabel = request.Window.StartsAt is null ? "1 nuit, ven. 17 juill. au sam. 18 juill." : "ven. 17 juill., 17 h",
                })
            .Reply<CreateCartRequest, CartResponse>(_ => new CartResponse { Cart = cart })
            .Reply<GetCartRequest, CartResponse>(_ => new CartResponse { Cart = cart })
            .Reply<SaleOpenCartsRequest, SaleOpenCartsResponse>(_ => new SaleOpenCartsResponse())
            .Reply<HistoryKeptSalesRequest, HistoryKeptSalesResponse>(_ => new HistoryKeptSalesResponse())
            .Reply<AssociateMemberRequest, CartResponse>(request =>
            {
                cart = cart.Clone();
                cart.MemberId = request.MemberId;
                cart.MemberDisplayName = "Marie-Christine Tremblay";
                return new CartResponse { Cart = cart };
            })
            .Reply<StayAddRequest, CartResponse>(_ => new CartResponse { Cart = cart = WithLine(cart, "A-02, 1 nuit", 7200) })
            .Reply<StayExtendRequest, CartResponse>(_ => new CartResponse { Cart = cart = WithLine(cart, "Prolongation A-04", 7200) })
            .Reply<AddItemRequest, CartResponse>(request => new CartResponse { Cart = cart = WithItem(cart, request.ProductId) })
            .Reply<StayCurrentRequest, StayCurrentResponse>(request => new StayCurrentResponse { Stay = request.MemberId == Marie ? Stays()[2] : null })
            .Reply<GetProductRequest, Product>(request => Items().Single(i => i.Sku == request.Sku))
            .Reply<GetItemRequest, Product>(request => new Product { ProductId = request.Sku == "LIVRAISON" ? "80" : "81", Sku = request.Sku })
            .Reply<ListCategoriesRequest, ListCategoriesResponse>(_ => Categories())
            .Reply<SearchProductsRequest, SearchProductsResponse>(request =>
            {
                SearchProductsResponse found = new() { PageInfo = new PageInfo { TotalPages = 1 } };
                foreach (Product good in Goods(request.ProductKind).Where(p => request.CategoryId.Length == 0 || p.CategoryId == request.CategoryId))
                {
                    good.ProductKind = request.ProductKind;
                    found.Items.Add(good);
                }
                return found;
            })
            .Reply<SearchMembersRequest, SearchMembersResponse>(_ => new SearchMembersResponse { Items = { Guests() } })
            .Reply<CustomerFilesRequest, CustomerFilesResponse>(_ => new CustomerFilesResponse())
            .Reply<GetMemberRequest, Member>(request => Guests().Single(m => m.MemberId == request.MemberId))
            .Reply<ListReservationsRequest, ListReservationsResponse>(_ => new ListReservationsResponse())
            .Reply<SearchTransactionsRequest, SearchTransactionsResponse>(_ => new SearchTransactionsResponse { Items = { Orders() } })
            .Reply<GetTransactionRequest, TransactionResponse>(request => new TransactionResponse { Transaction = Order(request.TransactionId) })
            .Reply<BillingGetAccountRequest, BillingAccount>(_ => Account())
            .Reply<CustomerCardOffersRequest, CustomerCardOffersResponse>(_ => new CustomerCardOffersResponse())
            .Reply<BillingQuoteSettlementRequest, BillingQuoteSettlementResponse>(request => new BillingQuoteSettlementResponse
            {
                TotalDue = new Money { Cents = Account().Invoices.Where(i => request.InvoiceTransactionIds.Contains(i.TransactionId)).Sum(i => i.BalanceDue.Cents) },
            });
    }

    private static Cart WithItem(Cart cart, string productId)
    {
        Product item = ((IEnumerable<Product>)[.. Items(), .. Goods("boutique"), .. Goods("restaurant")]).Single(i => i.ProductId == productId);
        return WithLine(cart, item.DisplayName, item.TilePrice.Price.Cents);
    }

    private static Cart WithLine(Cart cart, string name, long cents)
    {
        Cart changed = cart.Clone();
        changed.Lines.Add(new CartLine
        {
            LineId = Guid.CreateVersion7().ToString(),
            DisplayName = name,
            Quantity = new Quantity { MilliUnits = 1000 },
            LineTotal = new Money { Cents = cents },
            ShownSubtotal = new Money { Cents = cents },
        });
        changed.GrandTotal = new Money { Cents = (cart.GrandTotal?.Cents ?? 0) + cents };
        return changed;
    }

    private static Timestamp At(DateTime wall) => Timestamp.FromDateTime(DateTime.SpecifyKind(wall.AddHours(5), DateTimeKind.Utc));

    private static StayLocationPlan Plan(bool english)
    {
        StayLocationPlan plan = new();
        plan.Locations.Add(new StayLocation
        {
            LocationId = "1",
            Name = english ? "StillDeep Campground" : "Camping StillDeep",
            AttributesJson = """
                {"map":{"lake":"M 640 0 H 1000 V 214 C 940 246 860 232 790 214 C 712 194 654 150 640 92 C 634 60 636 28 640 0 Z",
                 "roads":["M 40 664 C 200 672 330 664 384 604 C 430 552 436 440 470 384","M 470 384 C 520 374 560 374 620 378","M 400 614 L 470 614"],
                 "entrance":{"x":40,"y":664,"label":"Accueil et dépanneur"},"places":[{"x":800,"y":640,"label":"Discothèque Le Quai"}]}}
                """,
        });
        plan.Locations.Add(Zone("2", english ? "Lakeside" : "Bord du lac", "A", """{"map":{"area":{"x":600,"y":286,"w":376,"h":226},"lake":"M 0 0 L 1000 0 L 1000 70 C 820 120 640 40 420 95 C 260 135 120 60 0 85 Z","roads":["M 0 315 C 300 295 700 335 1000 305"]}}""",
            english ? "Sites by the lake, water, 30 A power and sewer." : "Terrains au bord du lac, eau, électricité 30 A et égout."));
        plan.Locations.Add(Zone("3", english ? "Amenities" : "Services", "E", """{"map":{"area":{"x":470,"y":546,"w":230,"h":138},"roads":["M 0 300 H 1000"]}}""", ""));
        for (int i = 0; i < 20; i++)
        {
            string code = string.Create(CultureInfo.InvariantCulture, $"A-{i + 1:00}");
            plan.Locations.Add(new StayLocation
            {
                LocationId = (i + 10).ToString(CultureInfo.InvariantCulture),
                ParentId = "2",
                Name = english ? "Site " + code : "Terrain " + code,
                DisplayName = english ? "Site " + code : "Terrain " + code,
                Code = code,
                Capacity = 8,
                BookingUnit = StayBookingUnit.Night,
                CheckInTime = "15:00",
                CheckOutTime = "11:00",
                UnitPrice = new Money { Cents = i < 10 ? 7200 : 6200 },
                AttributesJson = string.Create(CultureInfo.InvariantCulture, $$"""{"map":{"x":{{30 + (i % 10 * 96)}},"y":{{(i < 10 ? 160 : 380)}},"w":80,"h":90},"services":"3 services 30 A","length_ft":35,"lakefront":{{(i < 10 ? "true" : "false")}},"pets":true}"""),
            });
        }
        plan.Locations.Add(Place("40", english ? "Main hall" : "Grande salle", "SALLE", 4500, stay: false, """{"map":{"x":60,"y":60,"w":380,"h":200}}"""));
        plan.Locations.Add(Place("41", english ? "Volleyball court" : "Terrain de volleyball", "VB", 0, stay: true, """{"map":{"x":520,"y":60,"w":200,"h":200}}"""));
        return plan;

        static StayLocation Zone(string id, string name, string code, string attributes, string description)
            => new() { LocationId = id, ParentId = "1", Name = name, DisplayName = name, Code = code, AttributesJson = attributes, Description = description };

        static StayLocation Place(string id, string name, string code, long cents, bool stay, string attributes) => new()
        {
            LocationId = id,
            ParentId = "3",
            Name = name,
            DisplayName = name,
            Code = code,
            BookingUnit = StayBookingUnit.Hour,
            RequiresStay = stay,
            UnitPrice = new Money { Cents = cents },
            AttributesJson = attributes,
        };
    }

    private static StayLocationStatesResponse States()
    {
        IReadOnlyList<Stay> stays = Stays();
        StayLocationStatesResponse states = new();
        foreach (StayLocation site in Plan(english: false).Locations.Where(l => l.BookingUnit != StayBookingUnit.Unspecified))
        {
            Stay? holder = stays.FirstOrDefault(s => s.LocationId == site.LocationId);
            states.Items.Add(new StayLocationStateEntry
            {
                LocationId = site.LocationId,
                State = holder is null ? StayLocationState.Free : holder.InHouse ? StayLocationState.InHouse : holder.Kind == "customer" ? StayLocationState.Booked : StayLocationState.Blocked,
                Holder = holder,
                Bookable = holder is null,
            });
        }
        return states;
    }

    /// <summary>The morning is over, the hall is booked at 15:00 and held in a cart at 16:00, the court closes at 21:00.</summary>
    private static StayStateSlotsResponse Slots(StayStateSlotsRequest request)
    {
        StayStateSlotsResponse response = new();
        DateTime first = request.Window.StartsAt.ToDateTime();
        for (int i = 0; i < request.SlotCount; i++)
        {
            int hour = 8 + i;
            StayStateSlot slot = new() { Window = new StayWindow { StartsAt = Timestamp.FromDateTime(first.AddHours(i)), Hours = 1 }, Past = hour < 12 };
            slot.Items.Add(new StayLocationStateEntry { LocationId = "40", State = hour == 15 ? StayLocationState.Booked : StayLocationState.Free, Held = hour == 16, Bookable = hour is >= 12 and not (15 or 16) });
            slot.Items.Add(new StayLocationStateEntry { LocationId = "41", State = hour >= 21 ? StayLocationState.Blocked : StayLocationState.Free, Bookable = hour is >= 12 and < 21 });
            response.Slots.Add(slot);
        }
        return response;
    }

    private static List<Stay> Stays()
    {
        DateTime day = new(2026, 7, 17);
        return
        [
            Guest(Arriving, "11", "A-02", "Sébastien Bouchard-Lafontaine", day.AddHours(15), day.AddDays(3).AddHours(11), StayStanding.Arriving, checkIn: true),
            Guest(Leaving, "12", "A-03", "Rosalie Gagnon", day.AddDays(-3).AddHours(15), day.AddHours(11), StayStanding.Overdue, checkOut: true),
            Guest("019a0000-0000-7000-8000-0000000e0003", "13", "A-04", "Marie-Christine Tremblay", day.AddDays(-2).AddHours(15), day.AddDays(5).AddHours(11), StayStanding.Staying, checkOut: true),
            Guest("019a0000-0000-7000-8000-0000000e0004", "19", "A-10", "Olivier Roy", day.AddDays(-9).AddHours(15), day.AddHours(18), StayStanding.Departing, checkOut: true),
            new Stay
            {
                StayId = "019a0000-0000-7000-8000-0000000e0005", LocationId = "20", LocationCode = "A-11", LocationName = "Terrain A-11", Kind = "maintenance", Status = "active",
                StartsAt = At(day), EndsAt = At(day.AddDays(2)), Live = true, Notes = "Borne électrique à réparer", BookingUnit = StayBookingUnit.Night,
            },
        ];
    }

    private static Stay Guest(string id, string location, string code, string name, DateTime from, DateTime to, StayStanding standing, bool checkIn = false, bool checkOut = false) => new()
    {
        StayId = id,
        LocationId = location,
        LocationCode = code,
        LocationName = "Terrain " + code,
        Kind = "customer",
        Status = "active",
        MemberId = Marie,
        MemberDisplayName = name,
        MemberPhone = "819 555-0142",
        PartySize = 4,
        InvoiceNumber = "RV5000042",
        TransactionOpen = checkOut,
        StartsAt = At(from),
        EndsAt = At(to),
        CheckedInAt = checkIn ? null : At(from),
        BookingUnit = StayBookingUnit.Night,
        Live = true,
        InHouse = !checkIn,
        Standing = standing,
        CanCheckIn = checkIn,
        CanCheckOut = checkOut,
        CanExtend = standing != StayStanding.Overdue,
    };

    private static List<Product> Items() =>
    [
        new Product { ProductId = "91", Sku = "ENTREE-CAMPEUR", DisplayName = "Entrée campeur", TilePrice = new SaleTilePrice { Kind = SaleTilePriceKind.Fixed, Price = new Money { Cents = 500 } }, RequiresAgeVerification = true },
        new Product { ProductId = "92", Sku = "ENTREE-SOIREE", DisplayName = "Entrée de la soirée", TilePrice = new SaleTilePrice { Kind = SaleTilePriceKind.Fixed, Price = new Money { Cents = 1200 } }, RequiresAgeVerification = true },
        new Product { ProductId = "93", Sku = "VESTIAIRE", DisplayName = "Vestiaire", TilePrice = new SaleTilePrice { Kind = SaleTilePriceKind.Fixed, Price = new Money { Cents = 300 } } },
    ];

    private static ListCategoriesResponse Categories()
    {
        ListCategoriesResponse categories = new();
        string[] names = ["Bois et feu", "Camping", "Épicerie", "Boissons", "Bonbons en vrac", "Bar"];
        for (int i = 0; i < names.Length; i++) categories.Items.Add(new Category { CategoryId = (i + 1).ToString(CultureInfo.InvariantCulture), DisplayName = names[i], DisplayOrder = i, ProductCount = 3 });
        return categories;
    }

    private static List<Product> Goods(string kind) => kind == "restaurant"
        ? [Good("61", "BIERE-FUT", "Bière en fût, verre de 16 oz", "6", 850), Good("62", "COLA", "Cola", "6", 350), Good("63", "PURGATOIRE", "Cocktail maison Le Quai", "6", 1100)]
        :
        [
            Good("51", "BOIS-SAC", "Sac de bois de chauffage, bûches d'érable", "1", 1200), Good("52", "ALLUME-FEU", "Allume-feu naturel", "1", 699),
            Good("53", "LANTERNE", "Lanterne à DEL rechargeable", "2", 3499), Good("54", "GUIMAUVES", "Guimauves géantes", "3", 449),
            Good("55", "PAIN-HD", "Pains à hot-dog", "3", 379), Good("56", "EAU-4L", "Eau de source 4 L", "4", 299),
            Good("57", "VRAC-SURETTES", "Surettes en vrac", "5", 249, "100 g"),
        ];

    private static Product Good(string id, string sku, string name, string category, long cents, string unit = "") => new()
    {
        ProductId = id,
        Sku = sku,
        DisplayName = name,
        CategoryId = category,
        TilePrice = new SaleTilePrice { Kind = SaleTilePriceKind.Fixed, Price = new Money { Cents = cents }, SaleUnit = unit },
    };

    private static List<Member> Guests() =>
    [
        new Member
        {
            MemberId = Marie, DisplayName = "Marie-Christine Tremblay", FirstName = "Marie-Christine", LastName = "Tremblay", Email = "marie.tremblay@example.com", Phone = "+18195550142",
            Addresses = { new MemberAddress { Kind = "residential", IsPrimary = true, Line1 = "100, rue des Exemples", City = "Drummondville", Region = "QC", PostalCode = "H0H 0H0", Country = "CA" } },
        },
        new Member { MemberId = "019a0000-0000-7000-8000-0000000f0002", DisplayName = "Olivier Roy", FirstName = "Olivier", LastName = "Roy", Email = "olivier.roy@example.com", Phone = "+18195550143" },
    ];

    private static List<TransactionSummary> Orders() =>
    [
        Sale("019a0000-0000-7000-8000-0000000d0001", "RE5000101", "Terrain A-04", "Marie-Christine Tremblay", 2650, "open", 9),
        Sale("019a0000-0000-7000-8000-0000000d0002", "RE5000102", "Terrain A-10", "Olivier Roy", 1899, "completed", 11),
    ];

    private static TransactionSummary Sale(string id, string number, string site, string customer, long cents, string status, int hour) => new()
    {
        TransactionId = id,
        InvoiceNumber = number,
        Type = "sale",
        Status = status,
        LocationProductId = "40",
        LocationName = site,
        MemberDisplayName = customer,
        GrandTotal = new Money { Cents = cents },
        OpenedAt = At(new DateTime(2026, 7, 17, hour, 20, 0)),
        FinalizedAt = At(new DateTime(2026, 7, 17, hour, 20, 0)),
    };

    private static Transaction Order(string id) => new()
    {
        TransactionId = id,
        Lines =
        {
            new TransactionLine { ProductId = "51", DisplayName = "Sac de bois de chauffage", Quantity = new Quantity { MilliUnits = 2000 } },
            new TransactionLine { ProductId = "54", DisplayName = "Guimauves géantes", Quantity = new Quantity { MilliUnits = 1000 } },
            new TransactionLine { ProductId = "80", DisplayName = "Livraison au terrain", Quantity = new Quantity { MilliUnits = 1000 } },
        },
    };

    private static BillingAccount Account() => new()
    {
        Balance = new Money { Cents = 9850 },
        HasAccount = true,
        Limit = new Money { Cents = 50000 },
        Available = new Money { Cents = 40150 },
        CardsBalance = new Money { Cents = 2500 },
        Invoices =
        {
            new Reservation { TransactionId = "019a0000-0000-7000-8000-0000000a0001", Number = "RV5000042", LocationName = "Terrain A-04", BalanceDue = new Money { Cents = 7200 }, OpenedAt = At(new DateTime(2026, 7, 15, 15, 12, 0)) },
            new Reservation { TransactionId = "019a0000-0000-7000-8000-0000000a0002", Number = "RV5000051", LocationName = "Terrain A-04", BalanceDue = new Money { Cents = 2650 }, OpenedAt = At(new DateTime(2026, 7, 16, 20, 3, 0)) },
        },
        AllCards = { new Card { Barcode = "CC-1042", DisplayName = "Carte Camping", CurrentBalance = new Money { Cents = 2500 }, MemberId = Marie, Rechargeable = true, Refundable = true } },
    };
}
