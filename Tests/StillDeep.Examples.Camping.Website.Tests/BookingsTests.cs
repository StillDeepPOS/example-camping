using System.Globalization;
using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Examples.Camping.Website.Site;

namespace StillDeep.Examples.Camping.Website.Tests;

/// <summary>
/// Orders of the booking website on the contract (<see cref="Bookings"/>), on a simulated link: one cart of the contract per
/// order in the guest's name, lines named in both languages by the engine (cart read once per language), amounts of the
/// engine, a refusal given by its code with the cart released, payment by the test card (tip under the label of the site,
/// key, closing in the same call), Camping Card that pays the whole order or nothing and cards offered by the engine,
/// payment of the account through the engine's settlement, and refusals the site does not name read in the post's table.
/// No page is rendered.
/// </summary>
public sealed class BookingsTests
{
    private const string MemberText = "019a0000-0000-7000-8000-00000000a001";
    private static readonly GuestSession Guest = new(Guid.Parse(MemberText, CultureInfo.InvariantCulture), "Marie Tremblay", "marie@example.com", "token");
    private static readonly TestCard Visa = new("Marie Tremblay", "4242 4242 4242 4242", "12/40", "123", new DateTime(2026, 11, 13, 12, 0, 0, DateTimeKind.Utc));

    private static Money Cents(long cents) => new() { Cents = cents, CurrencyCode = "CAD" };

    private static RpcException Refused(string code, string text = "Text of the call.")
        => new(new Status(StatusCode.FailedPrecondition, text), new Metadata { { Refusal.FailureCodeTrailer, code } });

    /// <summary>
    /// The website's post that sells: refusal texts, Toronto time zone, link online, cart opened in the guest's name. Like the
    /// server, it only attaches the customer of its session's token: the website's post has no employee right, and a customer
    /// named without a token is not found.
    /// </summary>
    private static FakeLink Site(string? location = null)
        => new FakeLink()
            .Reply<HostListRefusalTextsRequest, HostListRefusalTextsResponse>(request => new HostListRefusalTextsResponse { Locale = request.Locale, Version = "1" })
            .Reply<SessionClockRequest, SessionClock>(_ => new SessionClock { ZonesKnown = true, ServerZone = "America/Toronto" })
            .Reply<SessionZoneRulesRequest, SessionZoneRulesResponse>(_ => new SessionZoneRulesResponse
            {
                Rules = { new SessionZoneRules { Zone = "America/Toronto", FirstUtcOffsetSeconds = -18000, Fingerprint = "t" } },
            })
            .Reply<GetSyncStatusRequest, SyncStatus>(_ => new SyncStatus { Link = HostLinkState.Online })
            .Reply<CreateCartRequest, CartResponse>(_ => new CartResponse { Cart = new Cart { CartId = "c1", Status = CartStatus.Open } })
            .Reply<AssociateMemberRequest, CartResponse>(request => request.CustomerToken == Guest.Token && request.MemberId == MemberText
                ? new CartResponse
                {
                    Cart = new Cart { CartId = request.CartId, MemberId = request.MemberId, Status = CartStatus.Open, LocationProductId = location ?? string.Empty },
                }
                : throw new RpcException(new Status(StatusCode.NotFound, "Customer not found.")))
            .Reply<GetPostConfigRequest, PostConfig>(_ => new PostConfig { PaymentMethods = { new PaymentMethodInfo { Code = "card_web", TakesTip = true } } })
            .Reply<GetCartRequest, SaleCancelResponse>("CancelSale", _ => new SaleCancelResponse { Cancelled = true });

    /// <summary>A nightly site, its stay put in the cart by the engine and named by it in the language of the read.</summary>
    private static FakeLink Stays(FakeLink link, Func<StayAddRequest, CartResponse>? add = null)
    {
        string stayId = string.Empty;
        Func<StayAddRequest, CartResponse> adding = add ?? (request => new CartResponse { Cart = StayCart(request.StayId, CartStatus.Open) });
        return link
            .Reply<StayLocationPlanRequest, StayLocationPlan>(request => new StayLocationPlan
            {
                TimeZone = "America/Toronto",
                Locations =
                {
                    new StayLocation
                    {
                        LocationId = "2",
                        Code = "A-04",
                        DisplayName = request.Locale == "en-CA" ? "A-04 Site A-04" : "A-04 Terrain A-04",
                        BookingUnit = StayBookingUnit.Night,
                        Capacity = 6,
                    },
                },
            })
            .Reply<StayAddRequest, CartResponse>(request =>
            {
                CartResponse added = adding(request);
                stayId = request.StayId;
                return added;
            })
            .Reply<GetCartRequest, CartResponse>("GetCart", request => new CartResponse { Cart = StayCart(stayId, CartStatus.Open, locale: request.Locale) });
    }

    /// <param name="locale">Language of the read (<c>GetCart.locale</c>): the engine names the line of the stay in it; empty = French.</param>
    private static Cart StayCart(string stayId, CartStatus status, bool paid = false, string locale = "")
    {
        Cart cart = new()
        {
            CartId = "c1",
            Status = status,
            Subtotal = Cents(9200),
            DiscountTotal = Cents(0),
            TaxTotal = Cents(1378),
            GrandTotal = Cents(10578),
            RemainingDue = Cents(paid ? 0 : 10578),
            ReadyToFinalize = paid,
        };
        cart.Lines.Add(new CartLine
        {
            LineId = "l1",
            ProductId = "2",
            DisplayName = locale == "en-CA" ? "A-04 Site A-04: 2 nights" : "A-04 Terrain A-04 : 2 nuits",
            Quantity = new Quantity { MilliUnits = 2000 },
            ShownSubtotal = Cents(9200),
            Stay = new StaySaleLine { StayId = stayId, LocationId = "2", Units = 2 },
        });
        return cart;
    }

    /// <summary>The website's post opened on the simulated link; the page that orders is in French (set by the test itself).</summary>
    private static async Task<(CampPost Post, Bookings Bookings)> OpenAsync(FakeLink link)
    {
        CampPost post = new(Options.Create(new CampOptions()), NullLogger<CampPost>.Instance);
        await post.OpenContractAsync(link, CancellationToken.None);
        return (post, new Bookings(post, Options.Create(new CampOptions()), TimeProvider.System, NullLogger<Bookings>.Instance));
    }

    private static async Task CloseAsync(CampPost post, Bookings bookings)
    {
        bookings.Dispose();
        await post.StopAsync(CancellationToken.None);
        post.Dispose();
    }

    private static DateOnly Soon() => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

    [Fact]
    public async Task A_stay_is_a_contract_cart_of_the_guest_named_in_both_languagesAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = Stays(Site());
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            OrderOutcome outcome = await bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None);

            Order order = Assert.IsType<Order>(outcome.Order);
            Assert.Null(outcome.Error);
            // The guest is attached by the token of their session: the website's post has no employee right.
            AssociateMemberRequest associated = Assert.Single(link.Requests<AssociateMemberRequest>());
            Assert.Equal((MemberText, Guest.Token), (associated.MemberId, associated.CustomerToken));
            Assert.Empty(associated.PaymentExtension);
            StayAddRequest added = Assert.Single(link.Requests<StayAddRequest>());
            Assert.Equal(("c1", "2", 2), (added.CartId, added.LocationId, added.PartySize));
            Assert.Equal(Soon().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), added.Window.ArrivalDateIso);
            Assert.Equal(Soon().AddDays(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), added.Window.DepartureDateIso);
            Assert.Equal("fr-CA", link.HeadersOf<StayAddRequest>().GetValue(IntelligenceClient.DisplayLocaleHeader));
            OrderLine line = Assert.Single(order.Lines);
            Assert.Equal(new SiteText("A-04 Terrain A-04 : 2 nuits", "A-04 Site A-04: 2 nights"), line.Label);
            Assert.Equal(line.Label, order.Title);
            // The engine names the line in each language: the site rebuilds neither the name of the location nor its window.
            Assert.Equal(["fr-CA", "en-CA"], link.Requests<GetCartRequest>().Select(r => r.Locale));
            Assert.Empty(link.Requests<StayQuoteRequest>());
            Assert.Equal((2m, 9200L), (line.Quantity, line.Total.Cents));
            Assert.Equal((9200L, 1378L, 10578L), (order.Subtotal.Cents, order.Tax.Cents, order.Total.Cents));
            Assert.DoesNotContain("CancelSale", link.Methods());
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    [Fact]
    public async Task A_refused_order_gives_its_code_and_releases_its_cartAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = Stays(Site(), _ => throw Refused("location_taken"));
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            OrderOutcome outcome = await bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None);
            OrderOutcome early = await bookings.StayAsync(Guest, 2, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2), Soon(), 2, CancellationToken.None);

            Assert.Null(outcome.Order);
            Assert.Equal("location_taken", outcome.Error);
            Assert.Equal("dates_invalid", early.Error);
            Assert.Equal(2, link.Methods().Count(m => m == "CancelSale"));
            Assert.All(link.Requests<GetCartRequest>(), request => Assert.Equal("c1", request.CartId));
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>
    /// A guest session the server no longer knows (expired, server restarted): no customer is attached, the order is refused and
    /// its cart released before anything is put in it.
    /// </summary>
    [Fact]
    public async Task An_order_without_a_live_session_is_refused_and_releases_its_cartAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = Stays(Site());
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            OrderOutcome outcome = await bookings.StayAsync(Guest with { Token = "echu" }, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None);

            Assert.Null(outcome.Order);
            Assert.Equal(Bookings.SessionExpired, outcome.Error);
            Assert.Equal("echu", Assert.Single(link.Requests<AssociateMemberRequest>()).CustomerToken);
            Assert.Empty(link.Requests<StayAddRequest>());
            Assert.Contains("CancelSale", link.Methods());
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>
    /// A double click: the second request finds the order the first one opened, or is opening. Asked again for other dates, it is
    /// another order.
    /// </summary>
    [Fact]
    public async Task The_same_stay_asked_twice_is_one_orderAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = Stays(Site());
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            Task<OrderOutcome> Ask(int nights) => bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(nights), 2, CancellationToken.None);
            OrderOutcome[] clicks = await Task.WhenAll(Task.Run(() => Ask(2)), Task.Run(() => Ask(2)));
            Order order = Assert.IsType<Order>(clicks[0].Order);

            Assert.Same(order, clicks[1].Order);
            Assert.Same(order, (await Ask(2)).Order);
            Assert.Single(link.Requests<StayAddRequest>());
            Assert.NotSame(order, (await Ask(3)).Order);
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>The guest signed in again while their order waited: the sale is attached to their session of now before it is paid.</summary>
    [Fact]
    public async Task An_order_is_paid_by_the_session_of_nowAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        const string Later = "later";
        FakeLink link = Stays(Site())
            .Reply<AssociateMemberRequest, CartResponse>(request => new CartResponse { Cart = StayCart("s", CartStatus.Open) })
            .Reply<BeginPaymentRequest, CartResponse>(_ => throw Refused("sale_member_not_linked"));
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            Order order = Assert.IsType<Order>((await bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None)).Order);
            OrderOutcome ended = await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None);
            Assert.Equal(["token"], link.Requests<AssociateMemberRequest>().Select(r => r.CustomerToken));
            await bookings.PayAsync(order.Token, Guest with { Token = Later }, Visa, CancellationToken.None);

            // The engine's « not linked » is a session that ended: the guest signs in again.
            Assert.Equal(Bookings.SessionExpired, ended.Error);
            Assert.Equal(["token", Later], link.Requests<AssociateMemberRequest>().Select(r => r.CustomerToken));
            Assert.Equal(OrderState.Held, order.State);
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    [Fact]
    public async Task A_delivery_is_paid_by_card_with_its_tip_and_closed_onceAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        List<CartLine> lines = [];
        Cart Now(CartStatus status, bool paid = false)
        {
            Cart cart = new() { CartId = "c1", Status = status, LocationProductId = "12", GrandTotal = Cents(2000), ReadyToFinalize = paid };
            cart.Lines.AddRange(lines.Select(l => l.Clone()));
            return cart;
        }
        Product Item(GetItemRequest request) => (request.ProductId, request.Sku) switch
        {
            ("41", _) => new Product
            {
                ProductId = "41",
                Sku = "BOIS",
                DisplayName = request.Locale == "en-CA" ? "Firewood" : "Bois de chauffage",
                IsActive = true,
                ProductKind = "boutique",
                IsIntegerQuantity = true,
                CategoryName = "Bois et feu",
            },
            (_, "LIVRAISON") or ("90", _) => new Product { ProductId = "90", Sku = "LIVRAISON", DisplayName = request.Locale == "en-CA" ? "Delivery to your site" : "Livraison au terrain" },
            (_, "TIP") => new Product { ProductId = "91", Sku = "TIP", DisplayName = "Pourboire" },
            _ => throw new RpcException(new Status(StatusCode.NotFound, "Article inconnu.")),
        };
        FakeLink link = Site(location: "12")
            .Reply<StayCurrentRequest, StayCurrentResponse>(_ => new StayCurrentResponse { Stay = new Stay { LocationId = "12", LocationCode = "A-12", LocationName = "Terrain A-12" } })
            .Reply<GetItemRequest, Product>(Item)
            .Reply<AddItemRequest, CartResponse>(request =>
            {
                lines.Add(new CartLine { LineId = "l" + request.ProductId, ProductId = request.ProductId, DisplayName = "x", Quantity = request.Quantity ?? new Quantity { MilliUnits = 1000 }, ShownSubtotal = Cents(500) });
                return new CartResponse { Cart = Now(CartStatus.Open) };
            })
            .Reply<BeginPaymentRequest, CartResponse>(_ => new CartResponse { Cart = Now(CartStatus.PaymentPending) })
            .Reply<SelectPaymentMethodRequest, CartResponse>(_ => new CartResponse { Cart = Now(CartStatus.PaymentPending) })
            .Reply<BillingAddTipRequest, CartResponse>(request =>
            {
                lines.Add(new CartLine { LineId = "ltip", ProductId = request.TipProductId, DisplayName = "Pourboire", ItemKind = "tip", ShownSubtotal = request.Amount });
                return new CartResponse { Cart = Now(CartStatus.PaymentPending) };
            })
            .Reply<ProcessPaymentRequest, PaymentResponse>(_ => new PaymentResponse { Cart = Now(CartStatus.PaymentPending, paid: true), Transaction = new Transaction { ReceiptNumber = "RE5000007" } })
            .Reply<GetCartRequest, CartResponse>("GetCart", request =>
            {
                // The engine names each item again in the language of the read.
                Cart cart = Now(CartStatus.Open);
                bool english = request.Locale == "en-CA";
                foreach (CartLine line in cart.Lines)
                {
                    line.DisplayName = line.ProductId switch
                    {
                        "41" => english ? "Firewood" : "Bois de chauffage",
                        "90" => english ? "Delivery to your site" : "Livraison au terrain",
                        _ => line.DisplayName,
                    };
                }
                return new CartResponse { Cart = cart };
            });
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            OrderOutcome ordered = await bookings.DeliveryAsync(Guest, [(41, 3)], 200, CancellationToken.None);
            Order order = Assert.IsType<Order>(ordered.Order);
            OrderOutcome paid = await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None);
            OrderOutcome again = await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None);

            Assert.Equal(new SiteText("Livraison au terrain A-12", "Delivery to site A-12"), order.Title);
            AddItemRequest[] adds = [.. link.Requests<AddItemRequest>()];
            Assert.Equal(("41", 3000L), (adds[0].ProductId, adds[0].Quantity.MilliUnits));
            Assert.Equal("90", adds[1].ProductId);
            // Attaching the customer already set the site of their stay: the sale does not attach it a second time.
            Assert.DoesNotContain("AttachLocation", link.Methods());
            BillingAddTipRequest tip = Assert.Single(link.Requests<BillingAddTipRequest>());
            Assert.Equal((200L, "91", "Pourboire du livreur"), (tip.Amount.Cents, tip.TipProductId, tip.Label));
            ProcessPaymentRequest payment = Assert.Single(link.Requests<ProcessPaymentRequest>());
            Assert.Equal("card_web", payment.MethodCode);
            Assert.True(payment.FinalizeWhenPaid);
            Assert.NotEmpty(payment.IdempotencyKey);
            Assert.StartsWith("TEST-", payment.Reference, StringComparison.Ordinal);
            Assert.EndsWith("****4242", payment.Reference, StringComparison.Ordinal);
            Assert.Empty(link.Requests<FinalizeRequest>());
            Assert.Same(order, paid.Order);
            Assert.Same(order, again.Order);
            Assert.Equal(OrderState.Paid, order.State);
            Assert.Equal(["RE5000007"], order.InvoiceNumbers);
            Assert.Equal(
                [new SiteText("Bois de chauffage", "Firewood"), new SiteText("Livraison au terrain", "Delivery to your site"), new SiteText("Pourboire du livreur", "Delivery tip")],
                order.Lines.Select(l => l.Label));
            // The items are read once, in French (category of the company); their names come from the cart read again.
            Assert.All(link.Requests<GetItemRequest>(), request => Assert.Equal("fr-CA", request.Locale));
            Assert.Equal(["fr-CA", "en-CA"], link.Requests<GetCartRequest>().Select(r => r.Locale).Where(l => l.Length > 0));
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>
    /// The answer of the payment is lost while the engine records the sale: paid again, the order sends the same payment (key,
    /// approval) without touching the cart, which is gone, and gets the sale; the card named is the one that paid.
    /// </summary>
    [Fact]
    public async Task An_order_whose_payment_answer_was_lost_is_finished_by_the_same_paymentAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        bool sold = false;
        RpcException Gone() => new(new Status(StatusCode.NotFound, "Cart not found."));
        FakeLink link = Stays(Site())
            .Reply<BeginPaymentRequest, CartResponse>(_ => sold ? throw Gone() : new CartResponse { Cart = StayCart("s", CartStatus.PaymentPending) })
            .Reply<SelectPaymentMethodRequest, CartResponse>(_ => sold ? throw Gone() : new CartResponse { Cart = StayCart("s", CartStatus.PaymentPending) })
            .Reply<ProcessPaymentRequest, PaymentResponse>(_ =>
            {
                if (sold) return new PaymentResponse { Payment = new Payment(), Transaction = new Transaction { ReceiptNumber = "RE5000009" } };
                sold = true;
                throw new RpcException(new Status(StatusCode.Unavailable, "Link down."));
            });
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            Order order = Assert.IsType<Order>((await bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None)).Order);
            TestCard other = new("Marie Tremblay", "5555 5555 5555 4444", "12/40", "123", new DateTime(2026, 11, 13, 12, 0, 0, DateTimeKind.Utc));

            OrderOutcome lost = await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None);
            OrderOutcome paid = await bookings.PayAsync(order.Token, Guest, other, CancellationToken.None);

            Assert.Null(lost.Order);
            Assert.Same(order, paid.Order);
            Assert.Equal(OrderState.Paid, order.State);
            Assert.Equal(["RE5000009"], order.InvoiceNumbers);
            Assert.Equal("carte ****4242", order.PaidWith);
            IReadOnlyList<ProcessPaymentRequest> payments = link.Requests<ProcessPaymentRequest>();
            Assert.Equal(2, payments.Count);
            Assert.Equal(payments[0], payments[1]);
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>An order whose sale was sent to the server without an answer: the engine freezes the cart and follows the sale.</summary>
    private static FakeLink Unanswered(Func<HistoryDocumentOutcome> outcome, Func<bool> answers)
        => Stays(Site())
            .Reply<BeginPaymentRequest, CartResponse>(_ => new CartResponse { Cart = StayCart("s", CartStatus.PaymentPending) })
            .Reply<SelectPaymentMethodRequest, CartResponse>(_ => new CartResponse { Cart = StayCart("s", CartStatus.PaymentPending) })
            .Reply<ProcessPaymentRequest, PaymentResponse>(_ => new PaymentResponse { Payment = new Payment(), Cart = StayCart("s", CartStatus.PaymentPending, paid: true) })
            .Reply<FinalizeRequest, TransactionResponse>(_ => answers()
                ? new TransactionResponse { Transaction = new Transaction { ReceiptNumber = "RE5000011" } }
                : throw Refused("sale_unconfirmed"))
            .Reply<GetCartRequest, CartResponse>("CancelPayment", _ => new CartResponse { Cart = StayCart("s", CartStatus.Open) })
            .Reply<HistoryDocumentOutcomeRequest, HistoryDocumentOutcome>(_ => outcome());

    private static HistoryDocumentOutcome Fate(HistoryDocumentState state)
        => new() { State = state, Transaction = state == HistoryDocumentState.Recorded ? new Transaction { ReceiptNumber = "RE5000010" } : null };

    /// <summary>The engine finds the sale recorded at once: the camper is told their order is paid, not that it failed.</summary>
    [Fact]
    public async Task A_payment_without_an_answer_found_recorded_is_paidAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        (CampPost post, Bookings bookings) = await OpenAsync(Unanswered(() => Fate(HistoryDocumentState.Recorded), () => false));
        try
        {
            Order order = Assert.IsType<Order>((await bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None)).Order);

            OrderOutcome paid = await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None);

            Assert.Same(order, paid.Order);
            Assert.Equal((OrderState.Paid, "carte ****4242"), (order.State, order.PaidWith));
            Assert.Equal(["RE5000010"], order.InvoiceNumbers);
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>
    /// Nobody knows yet: the order stays held, without a new payment nor a cancellation, until the engine knows. Recorded: the
    /// camper who wanted to cancel, or to pay again, finds it paid once.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_payment_without_an_answer_is_neither_taken_again_nor_cancelledAsync(bool cancels)
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        HistoryDocumentState state = HistoryDocumentState.Unconfirmed;
        FakeLink link = Unanswered(() => Fate(state), () => false);
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            Order order = Assert.IsType<Order>((await bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None)).Order);

            Assert.Equal("sale_unconfirmed", (await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None)).Error);
            Assert.Equal("sale_unconfirmed", (await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None)).Error);
            await bookings.CancelAsync(order.Token, Guest);
            Assert.True(order is { State: OrderState.Held, Unconfirmed: true });
            Assert.DoesNotContain("CancelSale", link.Methods());
            Assert.Single(link.Requests<ProcessPaymentRequest>());

            state = HistoryDocumentState.Recorded;
            if (cancels) await bookings.CancelAsync(order.Token, Guest);
            else await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None);

            Assert.Equal((OrderState.Paid, "carte ****4242"), (order.State, order.PaidWith));
            Assert.Equal(["RE5000010"], order.InvoiceNumbers);
            Assert.DoesNotContain("CancelSale", link.Methods());
            Assert.Single(link.Requests<ProcessPaymentRequest>());
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>The sale was not recorded: the cart is open again with its payment, and the same payment finishes the order.</summary>
    [Fact]
    public async Task A_payment_without_an_answer_not_recorded_is_finished_by_the_same_oneAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        bool answers = false;
        FakeLink link = Unanswered(() => Fate(HistoryDocumentState.NotRecorded), () => answers);
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            Order order = Assert.IsType<Order>((await bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None)).Order);

            Assert.NotNull((await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None)).Error);
            Assert.True(order is { State: OrderState.Held, Unconfirmed: false });
            answers = true;
            Assert.Same(order, (await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None)).Order);

            Assert.Equal(["RE5000011"], order.InvoiceNumbers);
            Assert.Single(link.Requests<ProcessPaymentRequest>().Distinct());
            Assert.Single(link.Requests<FinalizeRequest>().Distinct());
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>
    /// The Camping Card pays the whole order or nothing (<c>whole_due</c>): a card that does not cover it is refused by the
    /// engine without any payment, the order leaves the checkout and stays payable by credit card. The refusal shows as the
    /// post writes it in the language of the page, the card named with its balance and the amount due.
    /// </summary>
    [Fact]
    public async Task A_camping_card_that_does_not_cover_the_order_pays_nothingAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        const string Written = "La carte FC5000123 n'a que 50,00 $ : elle ne paie pas les 62,50 $ qui restent. Payez autrement.";
        RpcException notCovered = new(new Status(StatusCode.FailedPrecondition, Written), new Metadata
        {
            { Refusal.FailureCodeTrailer, "card_balance_insufficient" },
            { Refusal.MessageLocaleTrailer, "fr-CA" },
            { "x-balance-cents", "5000" },
            { "x-due-cents", "6250" },
        });
        FakeLink link = Stays(Site())
            .Reply<CustomerBillingAccountRequest, BillingAccount>(_ => new BillingAccount
            {
                Cards = { new Card { Barcode = "FC5000123", MemberId = MemberText, CurrentBalance = Cents(5000) } },
            })
            .Reply<BeginPaymentRequest, CartResponse>(_ => new CartResponse { Cart = StayCart("s", CartStatus.PaymentPending) })
            .Reply<CustomerCardUseRequest, CustomerCardUseResponse>(_ => throw notCovered)
            .Reply<GetCartRequest, CartResponse>("CancelPayment", _ => new CartResponse { Cart = StayCart("s", CartStatus.Open) });
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            Order order = Assert.IsType<Order>((await bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None)).Order);
            OrderOutcome uncovered = await bookings.PayWithCampCardAsync(order.Token, Guest, "FC5000123", CancellationToken.None);
            OrderOutcome foreign = await bookings.PayWithCampCardAsync(order.Token, Guest, "FC9999999", CancellationToken.None);

            Assert.Equal("card_balance_insufficient", uncovered.Error);
            CustomerCardUseRequest used = Assert.Single(link.Requests<CustomerCardUseRequest>());
            Assert.Equal(("FC5000123", true), (used.Code, used.WholeDue));
            Assert.Null(used.Amount);
            // Nothing was taken: the order only leaves the checkout.
            Assert.Contains("CancelPayment", link.Methods());
            Assert.Empty(link.Requests<FinalizeRequest>());
            Assert.Equal("camp_card_unknown", foreign.Error);
            Assert.Null(foreign.Shown);
            Assert.Equal(OrderState.Held, order.State);
            Assert.Equal(Written, uncovered.Shown);
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>
    /// The order page offers only the cards the engine says can pay it whole (<c>Card.covers_due</c>, account read with the
    /// cart of the order): the site compares no balance.
    /// </summary>
    [Fact]
    public async Task Only_the_cards_that_cover_the_order_are_offeredAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = Stays(Site())
            .Reply<BillingGetAccountRequest, BillingAccount>(_ => new BillingAccount
            {
                Cards =
                {
                    new Card { Barcode = "FC5000123", MemberId = MemberText, CurrentBalance = Cents(5000), CoversDue = true },
                    new Card { Barcode = "FC5000124", MemberId = MemberText, CurrentBalance = Cents(99999), CoversDue = false },
                    new Card { Barcode = "FC5000125", MemberId = MemberText, CurrentBalance = Cents(5000), CoversDue = true, UnusableCode = "card_expired" },
                },
            });
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            Order order = Assert.IsType<Order>((await bookings.StayAsync(Guest, 2, Soon(), Soon().AddDays(2), 2, CancellationToken.None)).Order);
            IReadOnlyList<Card> offered = await bookings.CampCardsForAsync(order.Token, Guest, CancellationToken.None);

            Assert.Equal(["FC5000123"], offered.Select(c => c.Barcode));
            BillingGetAccountRequest asked = Assert.Single(link.Requests<BillingGetAccountRequest>());
            Assert.Equal((order.Sale!.CartId, string.Empty), (asked.CartId, asked.MemberId));
            Assert.Empty(await bookings.CampCardsForAsync(Guid.NewGuid(), Guest, CancellationToken.None));
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    [Fact]
    public async Task The_chosen_invoices_are_paid_together_by_the_engineAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        Guid first = Guid.Parse("019a0000-0000-7000-8000-0000000b0041", CultureInfo.InvariantCulture);
        Guid second = Guid.Parse("019a0000-0000-7000-8000-0000000b0042", CultureInfo.InvariantCulture);
        Reservation invoice = new() { TransactionId = ContractIds.Text(first), Number = "RV5000041", BalanceDue = Cents(4500), Status = "open" };
        FakeLink link = Site()
            .Reply<CustomerBillingAccountRequest, BillingAccount>(_ => new BillingAccount
            {
                Balance = Cents(8000),
                Invoices = { invoice, new Reservation { TransactionId = ContractIds.Text(second), Number = "RV5000042", BalanceDue = Cents(3500), Status = "open" } },
            })
            .Reply<BillingQuoteSettlementRequest, BillingQuoteSettlementResponse>(_ => new BillingQuoteSettlementResponse
            {
                Invoices = { new BillingSettlementInvoice { Invoice = invoice, Due = Cents(4500) } },
                InvoicesDue = Cents(4500),
                TotalDue = Cents(4500),
            })
            .Reply<BillingPaySettlementRequest, BillingPaySettlementResponse>(request => new BillingPaySettlementResponse
            {
                PaidInvoices = { new Transaction { TransactionId = request.InvoiceTransactionIds[0], ReceiptNumber = "RV5000041" } },
            });
        (CampPost post, Bookings bookings) = await OpenAsync(link);
        try
        {
            OrderOutcome none = await bookings.AccountAsync(Guest, [], CancellationToken.None);
            Order order = Assert.IsType<Order>((await bookings.AccountAsync(Guest, [first], CancellationToken.None)).Order);
            OrderOutcome paid = await bookings.PayAsync(order.Token, Guest, Visa, CancellationToken.None);

            Assert.Equal("account_none_chosen", none.Error);
            Assert.Equal([ContractIds.Text(first)], Assert.Single(link.Requests<BillingQuoteSettlementRequest>()).InvoiceTransactionIds);
            OrderLine line = Assert.Single(order.Lines);
            Assert.Equal((new SiteText("Facture RV5000041", "Invoice RV5000041"), 4500L), (line.Label, line.Total.Cents));
            Assert.Equal((4500L, 0L), (order.Total.Cents, order.Tax.Cents));
            BillingPaySettlementRequest settled = Assert.Single(link.Requests<BillingPaySettlementRequest>());
            Assert.Equal([ContractIds.Text(first)], settled.InvoiceTransactionIds);
            Assert.Equal("card_web", settled.MethodCode);
            Assert.StartsWith("TEST-", settled.Reference, StringComparison.Ordinal);
            Assert.Null(paid.Error);
            Assert.Equal(OrderState.Paid, order.State);
            Assert.Equal(["RV5000041"], order.InvoiceNumbers);
            Assert.Empty(link.Requests<CreateCartRequest>());
        }
        finally
        {
            await CloseAsync(post, bookings);
        }
    }

    /// <summary>
    /// A refusal the site does not name: the text of the post in the language of the page; a code without an English translation
    /// (the English table returns the French) keeps the general English text. The codes of the shift read as a booking closed
    /// for the moment.
    /// </summary>
    [Fact]
    public async Task A_refusal_the_site_does_not_word_comes_from_the_postAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = new FakeLink().Reply<HostListRefusalTextsRequest, HostListRefusalTextsResponse>(request => new HostListRefusalTextsResponse
        {
            Locale = request.Locale,
            Version = "1",
            Texts =
            {
                new HostRefusalText { Code = "location_taken", Message = request.Locale == "en-CA" ? "This site is taken." : "Cet emplacement est pris." },
                new HostRefusalText { Code = "table_busy", Message = "Cette table est occupée." },
            },
        });
        using IntelligenceClient client = new(link);
        RefusalTexts french = new();
        RefusalTexts english = new();
        await french.LoadAsync(client, "fr-CA");
        await english.LoadAsync(client, "en-CA");

        Assert.Equal("Cet emplacement est pris.", Messages.Explain("location_taken", false, french, english));
        Assert.Equal("This site is taken.", Messages.Explain("location_taken", true, french, english));
        Assert.Equal("Cette table est occupée.", Messages.Explain("table_busy", false, french, english));
        Assert.Equal("The order could not be processed. Try again.", Messages.Explain("table_busy", true, french, english));
        Assert.Equal("Online booking is closed for a moment. Try again shortly.", Messages.Explain("no_open_shift", true, french, english));
        Assert.Equal("La réservation en ligne est momentanément fermée. Réessayez dans un instant.", Messages.Explain("shift_closed", false, null, null));
        Assert.Equal("La commande n'a pas pu être traitée. Réessayez.", Messages.Explain("location_taken", false, null, null));
    }
}
