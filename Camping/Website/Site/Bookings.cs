using System.Collections.Concurrent;
using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Options;
using StillDeep.Examples.Camping.Common;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Hosting;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace StillDeep.Examples.Camping.Website.Site;

public enum OrderKind
{
    Stay,
    Facility,
    Delivery,
    Card,
    Account,
}

public enum OrderState
{
    Held,
    Paid,
    Cancelled,
}

/// <summary>
/// Text of an order in both languages of the website: the page shows its own (<see cref="SiteLanguage.Current"/>), even
/// when the camper changes language after ordering.
/// </summary>
public sealed record SiteText(string French, string English)
{
    public string Shown => SiteLanguage.Current.TwoLetterISOLanguageName == "en" ? English : French;

    public static SiteText Of(Func<CultureInfo, string> text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new(text(SiteLanguage.French), text(SiteLanguage.English));
    }

    public override string ToString() => Shown;
}

/// <summary>
/// Order line as the engine bills it (before taxes, its child lines included), named in both languages.
/// </summary>
public sealed record OrderLine(SiteText Label, decimal Quantity, Money Total);

/// <summary>
/// Contract cart of an order: its id, its last state returned by the engine, the name of its lines in both languages,
/// and the keys that make a payment or a closing sent again after a lost answer happen only once.
/// </summary>
internal sealed class OrderCart(string cartId)
{
    public string CartId { get; } = cartId;

    /// <summary>Session of the camper that attached them to the cart: the server asks for a live one again at the payment.</summary>
    public string GuestToken { get; set; } = string.Empty;

    private readonly HashSet<string> _ownLabels = new(StringComparer.Ordinal);

    public Cart? Cart { get; set; }

    /// <summary>
    /// Name of each line in both languages, by <c>line_id</c>: the one the engine gives in each language (<see
    /// cref="Name(Cart, Cart)"/>), or the website's own (<see cref="NameOwn"/>); a line without a name keeps the
    /// engine's.
    /// </summary>
    public Dictionary<string, SiteText> Labels { get; } = new(StringComparer.Ordinal);

    /// <summary>The delivery tip is in the cart.</summary>
    public bool Tipped { get; set; }

    /// <summary>
    /// The payment sent, kept until the sale is closed or the payment left: it goes again as it was (same key, same approval), so
    /// the engine returns its first answer, even once the sale is recorded and its cart gone.
    /// </summary>
    public ProcessPaymentRequest? Payment { get; set; }

    public string? FinalizeKey { get; set; }

    /// <summary>
    /// The engine does not know yet if the sale is recorded (refusal <c>sale_unconfirmed</c>: the server's answer was lost). The
    /// cart takes no gesture until its fate is known (<c>HistoryRecoveryService.GetDocumentOutcome</c>).
    /// </summary>
    public bool Unconfirmed { get; set; }

    /// <summary>
    /// Names the cart lines as the engine reads them in French and in English (<c>GetCart</c> with <c>locale</c>):
    /// item, stay « location: dates », card « card (tier) ». A line the website named itself keeps its text.
    /// </summary>
    public void Name(Cart french, Cart english)
    {
        ArgumentNullException.ThrowIfNull(french);
        ArgumentNullException.ThrowIfNull(english);
        Dictionary<string, string> englishNames = english.Lines.ToDictionary(l => l.LineId, l => l.DisplayName, StringComparer.Ordinal);
        foreach (CartLine line in french.Lines.Where(l => l.ParentLineId.Length == 0 && !_ownLabels.Contains(l.LineId)))
        {
            Labels[line.LineId] = new SiteText(line.DisplayName, englishNames.GetValueOrDefault(line.LineId) ?? line.DisplayName);
        }
    }

    /// <summary>
    /// Names, by the website, the cart lines still without a name that satisfy <paramref name="match"/> (delivery tip).
    /// </summary>
    public void NameOwn(Func<CartLine, bool> match, SiteText label)
    {
        if (Cart is null) return;
        foreach (CartLine line in Cart.Lines.Where(l => l.ParentLineId.Length == 0 && !Labels.ContainsKey(l.LineId) && match(l)))
        {
            Labels[line.LineId] = label;
            _ownLabels.Add(line.LineId);
        }
    }

    /// <summary>
    /// Name of the last line that satisfies <paramref name="match"/>; <paramref name="otherwise"/> without one.
    /// </summary>
    public SiteText LabelOf(Func<CartLine, bool> match, SiteText otherwise)
        => Cart?.Lines.LastOrDefault(l => l.ParentLineId.Length == 0 && match(l)) is { } line ? Labels.GetValueOrDefault(line.LineId) ?? otherwise : otherwise;
}

/// <summary>
/// A camper's order: a contract cart opened by the website's post (nights or hours held on the server until <see
/// cref="HeldUntil"/>), or the payment of their account (chosen invoices). Paid, it keeps its invoice numbers.
/// </summary>
public sealed class Order(Guid token, Guid memberId, OrderKind kind, SiteText title, DateTime heldUntil)
{
    public Guid Token { get; } = token;

    public Guid MemberId { get; } = memberId;

    public OrderKind Kind { get; } = kind;

    public SiteText Title { get; } = title;

    public DateTime HeldUntil { get; } = heldUntil;

    public SemaphoreSlim Gate { get; } = new(1, 1);

    public OrderState State { get; set; } = OrderState.Held;

    public IReadOnlyList<OrderLine> Lines { get; set; } = [];

    public Money Subtotal { get; set; } = new();

    public Money Discount { get; set; } = new();

    public Money Tax { get; set; } = new();

    public Money Total { get; set; } = new();

    /// <summary>What was asked, place and window: the same request sent again (double click) finds this order. Null when it may be ordered twice.</summary>
    internal string? Wish { get; init; }

    /// <summary>Delivery tip, added when paying by credit card.</summary>
    public long TipCents { get; init; }

    public List<string> InvoiceNumbers { get; } = [];

    public string? PaidWith { get; set; }

    public DateTime FinishedAt { get; set; }

    /// <summary>Contract cart of the sale; null for the payment of the account.</summary>
    internal OrderCart? Sale { get; init; }

    /// <summary>
    /// The payment was sent and nobody knows yet if the sale is recorded: neither expired nor cancelled until the post knows.
    /// </summary>
    public bool Unconfirmed => State == OrderState.Held && Sale is { Unconfirmed: true };

    /// <summary>Account invoices paid together (<c>Reservation.transaction_id</c>), in payment order.</summary>
    internal IReadOnlyList<string> InvoiceIds { get; init; } = [];

    /// <summary>Account invoices already paid: another try pays only the others.</summary>
    internal HashSet<string> PaidInvoiceIds { get; } = new(StringComparer.Ordinal);
}

/// <summary>
/// Result of a gesture: the order, or the refusal code (put into words by <see cref="Messages.Explain(string?)"/>,
/// unless the post writes the text: <see cref="Shown"/>).
/// </summary>
public sealed record OrderOutcome(Order? Order, string? Error)
{
    /// <summary>
    /// Refusal text as the post writes it in the page's language, shown instead of the website's words; null when the
    /// website names the refusal itself. Example: a card that does not pay everything, named with its balance and the
    /// amount due.
    /// </summary>
    public string? Shown { get; init; }

    public static OrderOutcome Refused(string? code) => new(null, code ?? "sale_refused");
}

/// <summary>
/// A camper's account as their page shows it, in the page's language: open invoices, balance and limit (<see
/// cref="Account"/>), their Camping Cards and their family's, empty and expired ones included (<see cref="Cards"/>),
/// cards on sale.
/// </summary>
public sealed record GuestAccount(BillingAccount Account, IReadOnlyList<Card> Cards, IReadOnlyList<CustomerCardOffer> Offers);

/// <summary>
/// Where a camper stays right now, or why it could not be read (<see cref="Refused"/>). Neither: the server says they do not stay
/// at the campground.
/// </summary>
public sealed record GuestStay(Stay? Stay, string? Refused);

/// <summary>
/// The website's orders, through the contract of its post (<see cref="SiteContract"/>): one cart per order, held under
/// the post's service shift, in the name of the signed-in camper: stay by the night, hall or court by the hour (the
/// server holds the units as soon as they are added and refuses a taken location or a court reserved to campers),
/// delivery to the site (items, delivery, tip), Camping Card (purchase or reload), and payment of the account (invoices
/// paid together by <c>BillingService.PaySettlement</c>). Prices, taxes and totals are the engine's. An order not paid
/// in time is cancelled. Payment by <see cref="TestCard"/> (nothing is charged) or by the Camping Card.
/// </summary>
internal sealed partial class Bookings(CampPost post, IOptions<CampOptions> options, TimeProvider clock, ILogger<Bookings> log) : ResilientBackgroundService
{
    public const int MaxNights = 30;
    public const int MaxHours = 4;
    public const int MaxItems = 20;
    public static readonly long[] Tips = [0, 100, 200, 500];

    /// <summary>
    /// Label of the delivery tip line: the French one is written on the sale, the English one is only shown.
    /// </summary>
    private static readonly SiteText DeliveryTip = new("Pourboire du livreur", "Delivery tip");
    private const string TipKind = "tip";

    /// <summary>Refusal of the engine while it does not know if a sale is recorded.</summary>
    private const string SaleUnconfirmed = "sale_unconfirmed";
    /// <summary>The server no longer knows the camper's session: they sign in again (<see cref="Guests.EndAsync"/>).</summary>
    public const string SessionExpired = "session_expired";
    private static readonly TimeSpan KeepFinished = TimeSpan.FromHours(2);
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    /// <summary>Orders being opened, by camper and wish: a second click waits for the answer of the first.</summary>
    private readonly ConcurrentDictionary<(Guid Member, string Wish), Lazy<Task<OrderOutcome>>> _opening = new();

    /// <summary>The camper's order, never someone else's.</summary>
    public Order? Find(Guid token, GuestSession? guest)
        => guest is not null && _orders.GetValueOrDefault(token) is { } order && order.MemberId == guest.MemberId ? order : null;

    /// <summary>Stay by the night on a site or in a cabin.</summary>
    public Task<OrderOutcome> StayAsync(GuestSession guest, long locationId, DateOnly arrival, DateOnly departure, int party, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(guest);
        string wish = string.Create(CultureInfo.InvariantCulture, $"{locationId} {arrival:yyyy-MM-dd} {departure:yyyy-MM-dd} {party}");
        return OnceAsync(guest, wish, () => StartAsync(guest, OrderKind.Stay, async (contract, page, sale) =>
        {
            StayLocation location = await LocationAsync(contract, locationId, StayBookingUnit.Night, ct).ConfigureAwait(false);
            DateOnly today = DateOnly.FromDateTime(await contract.WallAsync(clock.GetUtcNow().UtcDateTime, ct).ConfigureAwait(false));
            if (arrival < today || departure <= arrival || departure.DayNumber - arrival.DayNumber > MaxNights) throw new SiteRefusal("dates_invalid");
            if (party < 1 || (location.HasCapacity && party > location.Capacity)) throw new SiteRefusal("party_invalid");
            StayWindow window = new() { ArrivalDateIso = Iso(arrival), DepartureDateIso = Iso(departure) };
            return await AddStayAsync(contract, page, sale, location, window, party, ct).ConfigureAwait(false);
        }, 0, ct, wish));
    }

    /// <summary>
    /// Hall or sports court by the hour; a court reserved to campers requires a stay during the whole window.
    /// </summary>
    public Task<OrderOutcome> FacilityAsync(GuestSession guest, long locationId, DateTime localStart, int hours, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(guest);
        string wish = string.Create(CultureInfo.InvariantCulture, $"{locationId} {localStart:yyyy-MM-dd'T'HH:mm} {hours}");
        return OnceAsync(guest, wish, () => StartAsync(guest, OrderKind.Facility, async (contract, page, sale) =>
        {
            StayLocation location = await LocationAsync(contract, locationId, StayBookingUnit.Hour, ct).ConfigureAwait(false);
            DateTime now = await contract.WallAsync(clock.GetUtcNow().UtcDateTime, ct).ConfigureAwait(false);
            if (hours is < 1 or > MaxHours || localStart <= now || localStart.Minute != 0) throw new SiteRefusal("hours_invalid");
            DateTime startsAt = await contract.UtcOfAsync(localStart, ct).ConfigureAwait(false);
            StayWindow window = new() { StartsAt = Timestamp.FromDateTime(startsAt), Hours = hours };
            return await AddStayAsync(contract, page, sale, location, window, null, ct).ConfigureAwait(false);
        }, 0, ct, wish));
    }

    /// <summary>Delivery to the site where the camper stays: camp store items, delivery line, tip at payment.</summary>
    public async Task<OrderOutcome> DeliveryAsync(GuestSession guest, IReadOnlyList<(long ProductId, int Quantity)> items, long tipCents, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (!Tips.Contains(tipCents)) return OrderOutcome.Refused("tip_invalid");
        List<(long ProductId, int Quantity)> wanted = [.. items.Where(i => i.Quantity > 0)];
        if (wanted.Count == 0 || wanted.Count > MaxItems || wanted.Any(i => i.Quantity > 20)) return OrderOutcome.Refused("delivery_empty");
        return await StartAsync(guest, OrderKind.Delivery, async (contract, page, sale) =>
        {
            Stay stay = await StayOfAsync(contract, guest.MemberId, ct).ConfigureAwait(false) ?? throw new SiteRefusal("delivery_no_stay");
            // The attached customer already sets the site of their current stay; otherwise the sale takes it here.
            if (sale.Cart?.LocationProductId != stay.LocationId)
            {
                await ChangeAsync(sale, page.Client.Sales.AttachLocationAsync(
                    new AttachLocationRequest { CartId = sale.CartId, LocationProductId = stay.LocationId }, cancellationToken: ct).ResponseAsync).ConfigureAwait(false);
            }
            foreach ((long productId, int quantity) in wanted)
            {
                string id = ContractIds.Text(productId);
                Product product = await ProductAsync(contract.French, new GetItemRequest { ProductId = id }, "product_inactive", ct).ConfigureAwait(false);
                if (!product.IsActive || product.ProductKind != "boutique" || !product.IsIntegerQuantity || DeliveryCatalog.Excluded(product.Sku, product.CategoryName))
                {
                    throw new SiteRefusal("product_inactive");
                }
                await ChangeAsync(sale, page.Client.Sales.AddItemAsync(new AddItemRequest
                {
                    CartId = sale.CartId,
                    ProductId = id,
                    Quantity = new Quantity { MilliUnits = quantity * 1000L },
                }, cancellationToken: ct).ResponseAsync).ConfigureAwait(false);
            }
            Product delivery = await ProductAsync(contract.French, new GetItemRequest { Sku = CampItems.DeliverySku }, "product_inactive", ct).ConfigureAwait(false);
            await ChangeAsync(sale, page.Client.Sales.AddItemAsync(new AddItemRequest { CartId = sale.CartId, ProductId = delivery.ProductId }, cancellationToken: ct).ResponseAsync)
                .ConfigureAwait(false);
            await NameLinesAsync(contract, sale, ct).ConfigureAwait(false);
            string place = Place(stay);
            return new SiteText($"Livraison au terrain {place}", $"Delivery to site {place}");
        }, tipCents, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Camping Card: a new one at a purchase tier, or the reload of one of the camper's cards at a reload tier; the
    /// line and the order carry the name the engine gives in each language.
    /// </summary>
    public Task<OrderOutcome> CardAsync(GuestSession guest, long productId, long tierId, string? rechargeCode, CancellationToken ct)
    {
        return StartAsync(guest, OrderKind.Card, async (contract, page, sale) =>
        {
            string product = ContractIds.Text(productId);
            string tier = ContractIds.Text(tierId);
            (CustomerCardOffer offer, _) = await OfferAsync(contract.French, product, tier, rechargeCode is not null, ct).ConfigureAwait(false)
                ?? throw new SiteRefusal("card_load_invalid");
            // An empty or expired card can be reloaded too: it is looked up among all the camper's cards.
            if (rechargeCode is not null && !(await CampAccountAsync(page, guest, ct).ConfigureAwait(false)).AllCards.Any(c => c.Barcode == rechargeCode && IsHolder(c, guest.MemberId)))
            {
                throw new SiteRefusal("camp_card_unknown");
            }
            Task<CartResponse> added = rechargeCode is null
                ? page.Client.CustomerCard.SellCardAsync(new CustomerCardSaleRequest { CartId = sale.CartId, ProductId = product, TierId = tier }, cancellationToken: ct).ResponseAsync
                : page.Client.CustomerCard.ReloadCardAsync(new CustomerCardReloadRequest { CartId = sale.CartId, Code = rechargeCode, TierId = tier }, cancellationToken: ct).ResponseAsync;
            await ChangeAsync(sale, added).ConfigureAwait(false);
            await NameLinesAsync(contract, sale, ct).ConfigureAwait(false);
            return sale.LabelOf(l => l.ProductId == product, new SiteText(offer.DisplayName, offer.DisplayName));
        }, 0, ct);
    }

    /// <summary>
    /// Payment of the account: the chosen open invoices, together, at the balance the engine returns
    /// (<c>BillingService.QuoteSettlement</c>); the camper pays part of the account whenever they want. None chosen:
    /// refusal <c>account_none_chosen</c>.
    /// </summary>
    public async Task<OrderOutcome> AccountAsync(GuestSession guest, IReadOnlyCollection<Guid> chosen, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(guest);
        ArgumentNullException.ThrowIfNull(chosen);
        if (post.Contract is not { } contract || !post.IsOpen) return OrderOutcome.Refused("store_closed");
        PageContract page = contract.In(SiteLanguage.Current);
        try
        {
            BillingAccount account = await CampAccountAsync(page, guest, ct).ConfigureAwait(false);
            if (account.Balance is not { Cents: > 0 }) return OrderOutcome.Refused("account_settled");
            if (chosen.Count == 0) return OrderOutcome.Refused("account_none_chosen");
            List<string> open = [.. account.Invoices.Where(i => ContractIds.TryGuid(i.TransactionId, out Guid id) && chosen.Contains(id)).Select(i => i.TransactionId)];
            if (open.Count == 0) return OrderOutcome.Refused("account_settled");
            BillingQuoteSettlementRequest asked = new();
            asked.InvoiceTransactionIds.Add(open);
            BillingQuoteSettlementResponse due = await page.Client.Billing.QuoteSettlementAsync(asked, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
            Order order = new(Guid.NewGuid(), guest.MemberId, OrderKind.Account, new SiteText("Paiement de votre compte", "Payment of your account"),
                clock.GetUtcNow().UtcDateTime.AddMinutes(options.Value.HoldMinutes))
            {
                InvoiceIds = open,
            };
            Money none = new() { CurrencyCode = due.TotalDue?.CurrencyCode ?? string.Empty };
            order.Lines = [.. due.Invoices.Select(i => new OrderLine(new SiteText($"Facture {i.Invoice?.Number}", $"Invoice {i.Invoice?.Number}"), 1, i.Due ?? none))];
            order.Subtotal = due.InvoicesDue ?? none;
            order.Discount = none;
            order.Tax = none;
            order.Total = due.TotalDue ?? none;
            _orders[order.Token] = order;
            return new OrderOutcome(order, null);
        }
        catch (RpcException ex)
        {
            return OrderOutcome.Refused(Refused(ex));
        }
    }

    /// <summary>
    /// Pays the order with the typed card (test processor): the sale completes, or the account invoices are paid
    /// together. Sent twice, it returns the order already paid.
    /// </summary>
    public async Task<OrderOutcome> PayAsync(Guid token, GuestSession guest, TestCard card, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(card);
        return await PayingAsync(token, guest, async (page, order) =>
        {
            if (card.Problem() is { } problem) throw new SiteRefusal(problem);
            PostConfig config = await page.Client.Config.GetPostConfigAsync(new GetPostConfigRequest(), cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
            PaymentMethodInfo method = config.PaymentMethods.FirstOrDefault(m => string.Equals(m.Code, options.Value.PaymentMethodCode, StringComparison.Ordinal))
                ?? throw new SiteRefusal("payment_method_missing");
            string reference = card.Approve();
            if (order.Kind == OrderKind.Account)
            {
                await SettleAsync(page, order, method.Code, reference, ct).ConfigureAwait(false);
                order.PaidWith = PaidBy(reference);
            }
            else
            {
                await TenderAndFinalizeAsync(page, order, method, reference, order.TipCents, ct).ConfigureAwait(false);
            }
        }, ct).ConfigureAwait(false);
    }

    /// <summary>Confirms a free order (sports court for campers): the sale completes without a payment.</summary>
    public async Task<OrderOutcome> ConfirmFreeAsync(Guid token, GuestSession guest, CancellationToken ct)
        => await PayingAsync(token, guest, async (page, order) =>
        {
            if (order.Sale is not { } sale || order.Total.Cents != 0) throw new SiteRefusal("payment_incomplete");
            await BeginPaymentAsync(page, sale, ct).ConfigureAwait(false);
            order.PaidWith = SiteLanguage.T("réservation gratuite", "free booking");
            Transaction sold = await FinalizeAsync(page, sale, ct).ConfigureAwait(false);
            order.InvoiceNumbers.Add(sold.ReceiptNumber);
        }, ct).ConfigureAwait(false);

    /// <summary>
    /// Pays the order with a Camping Card of the camper (their own, or one their family shares) when its balance covers
    /// it: the card pays all that is left or nothing (<c>whole_due</c>); an order it does not cover refuses
    /// <c>card_balance_insufficient</c> without any payment, and is then paid by credit card.
    /// </summary>
    public async Task<OrderOutcome> PayWithCampCardAsync(Guid token, GuestSession guest, string code, CancellationToken ct)
        => await PayingAsync(token, guest, async (page, order) =>
        {
            if (order.Kind is OrderKind.Card or OrderKind.Account || order.Sale is not { } sale) throw new SiteRefusal("camp_card_unknown");
            Card card = (await CampAccountAsync(page, guest, ct).ConfigureAwait(false)).Cards.FirstOrDefault(c => c.Barcode == code && c.UnusableCode.Length == 0)
                ?? throw new SiteRefusal("camp_card_unknown");
            await BeginPaymentAsync(page, sale, ct).ConfigureAwait(false);
            CustomerCardUseResponse used = await page.Client.CustomerCard.UseCardAsync(
                new CustomerCardUseRequest { CartId = sale.CartId, Code = card.Barcode, WholeDue = true }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
            if (used.Cart is { } paid) sale.Cart = paid;
            order.PaidWith = SiteLanguage.T($"Carte Camping {card.Barcode}", $"Camping Card {card.Barcode}");
            Transaction sold = await FinalizeAsync(page, sale, ct).ConfigureAwait(false);
            order.InvoiceNumbers.Add(sold.ReceiptNumber);
            Show(order);
        }, ct).ConfigureAwait(false);

    /// <summary>
    /// The camper gives up: the sale is cancelled, its nights or hours released. An order whose payment turns out recorded is
    /// paid, not cancelled; while nobody knows, it stays held.
    /// </summary>
    public async Task CancelAsync(Guid token, GuestSession? guest)
    {
        if (Find(token, guest) is not { } order || post.Contract is not { } contract) return;
        await order.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (order.State == OrderState.Held) await GiveBackAsync(contract.In(SiteLanguage.Current), order).ConfigureAwait(false);
        }
        finally
        {
            order.Gate.Release();
        }
    }

    /// <summary>
    /// The camper's current stay by the night (<c>StayService.GetCurrentStay</c>). The server answers « no stay » for a session it
    /// no longer knows too: the session is then asked, so « you do not stay here » is only said when it is true.
    /// </summary>
    public async Task<GuestStay> CurrentStayAsync(GuestSession guest, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(guest);
        if (post.Contract is not { } contract) return new GuestStay(null, "store_closed");
        try
        {
            Stay? stay = await StayOfAsync(contract, guest.MemberId, ct).ConfigureAwait(false);
            if (stay is null)
            {
                await contract.Client.CustomerAccount.GetAccountAsync(new CustomerAccountRequest { Token = guest.Token }, cancellationToken: ct).ResponseAsync
                    .ConfigureAwait(false);
            }
            return new GuestStay(stay, null);
        }
        catch (RpcException ex)
        {
            return new GuestStay(null, Refused(ex) ?? "store_closed");
        }
    }

    /// <summary>
    /// Camping Cards the engine says can pay the whole order (<c>Card.covers_due</c>, account read through the order's
    /// cart); none for an unknown order, without a cart, or when the post does not answer. Payment by <see
    /// cref="PayWithCampCardAsync"/> stays the final check.
    /// </summary>
    public async Task<IReadOnlyList<Card>> CampCardsForAsync(Guid token, GuestSession guest, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(guest);
        if (Find(token, guest) is not { Sale: { } sale } || post.Contract is not { } contract) return [];
        try
        {
            BillingAccount account = await contract.In(SiteLanguage.Current).Client.Billing.GetAccountAsync(
                new BillingGetAccountRequest { CartId = sale.CartId }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
            return [.. account.Cards.Where(c => c.CoversDue && c.UnusableCode.Length == 0)];
        }
        catch (RpcException ex)
        {
            _ = Refused(ex);
            return [];
        }
    }

    /// <summary>
    /// The camper's account for their page, in the page's language: open invoices, balance, limit, their Camping Cards
    /// and those their family shares, empty and expired ones included (<c>CustomerAccountService.GetBillingAccount</c>,
    /// <c>all_cards</c>), and the cards on sale. Else the refusal: the session the server no longer knows
    /// (<see cref="SessionExpired"/>), or the post that has not started or does not answer.
    /// </summary>
    public async Task<(GuestAccount? Account, string? Refused)> GuestAccountAsync(GuestSession guest, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(guest);
        if (post.Contract is not { } contract) return (null, "store_closed");
        PageContract page = contract.In(SiteLanguage.Current);
        try
        {
            BillingAccount account = await CampAccountAsync(page, guest, ct).ConfigureAwait(false);
            CustomerCardOffersResponse offers = await page.Client.CustomerCard.ListCardOffersAsync(new CustomerCardOffersRequest(), cancellationToken: ct).ResponseAsync
                .ConfigureAwait(false);
            return (new GuestAccount(account, account.AllCards, offers.Items), null);
        }
        catch (RpcException ex)
        {
            return (null, Refused(ex) ?? "store_closed");
        }
    }

    /// <summary>The store's wall time of a UTC instant.</summary>
    public DateTime Wall(DateTime utc) => post.Contract is { } contract ? contract.Wall(utc) : utc;

    /// <summary>The store's wall time right now.</summary>
    public async Task<DateTime> LocalNowAsync(CancellationToken ct)
    {
        DateTime now = clock.GetUtcNow().UtcDateTime;
        return post.Contract is { } contract ? await contract.WallAsync(now, ct).ConfigureAwait(false) : now;
    }

    /// <summary>The site of a stay as the camper knows it: its code, else its name.</summary>
    public static string Place(Stay stay)
    {
        ArgumentNullException.ThrowIfNull(stay);
        return stay.LocationCode.Length > 0 ? stay.LocationCode : stay.LocationName;
    }

    /// <summary>Card whose holder is the camper (not one their family shares).</summary>
    public static bool IsHolder(Card card, Guid memberId)
    {
        ArgumentNullException.ThrowIfNull(card);
        return ContractIds.TryGuid(card.MemberId, out Guid holder) && holder == memberId;
    }

    /// <summary>
    /// The same request answered once: the order it already holds, or the one another click is opening. Without this, the second
    /// click of a double click is told that its own site was just taken.
    /// </summary>
    private async Task<OrderOutcome> OnceAsync(GuestSession guest, string wish, Func<Task<OrderOutcome>> open)
    {
        (Guid Member, string Wish) key = (guest.MemberId, wish);
        Lazy<Task<OrderOutcome>> opening = _opening.GetOrAdd(key, _ => new Lazy<Task<OrderOutcome>>(
            () => HeldFor(guest, wish) is { } held ? Task.FromResult(new OrderOutcome(held, null)) : open()));
        try
        {
            return await opening.Value.ConfigureAwait(false);
        }
        finally
        {
            _opening.TryRemove(new KeyValuePair<(Guid Member, string Wish), Lazy<Task<OrderOutcome>>>(key, opening));
        }
    }

    private Order? HeldFor(GuestSession guest, string wish)
        => _orders.Values.FirstOrDefault(o => o.MemberId == guest.MemberId && o.Wish == wish && o.State == OrderState.Held && clock.GetUtcNow().UtcDateTime < o.HeldUntil);

    /// <summary>
    /// Attaches the camper to the cart. The website's post has no employee rights: their session token lets it attach this one
    /// customer, and read their record at payment (cards that pay by themselves). A session the server no longer knows finds no
    /// customer.
    /// </summary>
    private static async Task AttachAsync(PageContract page, OrderCart sale, GuestSession guest, CancellationToken ct)
    {
        try
        {
            await ChangeAsync(sale, page.Client.Sales.AssociateMemberAsync(new AssociateMemberRequest
            {
                CartId = sale.CartId,
                MemberId = ContractIds.Text(guest.MemberId),
                CustomerToken = guest.Token,
            }, cancellationToken: ct).ResponseAsync).ConfigureAwait(false);
            sale.GuestToken = guest.Token;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            // Not found: the cart left the post, or the customer whose session ended.
            if (await GoneAsync(page, sale).ConfigureAwait(false)) throw;
            throw new SiteRefusal(SessionExpired);
        }
    }

    /// <summary>
    /// Opens the order: a contract cart in the camper's name, filled by <paramref name="fill"/>. The cart holds the
    /// post's service shift until it is paid, cancelled or abandoned: the day's rollover waits for it. Refused, the
    /// order gives its cart back.
    /// </summary>
    private async Task<OrderOutcome> StartAsync(
        GuestSession guest, OrderKind kind, Func<SiteContract, PageContract, OrderCart, Task<SiteText>> fill, long tipCents, CancellationToken ct, string? wish = null)
    {
        ArgumentNullException.ThrowIfNull(guest);
        if (post.Contract is not { } contract || !post.IsOpen) return OrderOutcome.Refused("store_closed");
        PageContract page = contract.In(SiteLanguage.Current);
        OrderCart? sale = null;
        try
        {
            CartResponse opened = await page.Client.Sales.CreateCartAsync(new CreateCartRequest(), cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
            if (opened.Cart is not { } cart) throw new SiteRefusal("refused_by_extension");
            sale = new OrderCart(cart.CartId) { Cart = cart };
            await AttachAsync(page, sale, guest, ct).ConfigureAwait(false);
            SiteText title = await fill(contract, page, sale).ConfigureAwait(false);
            Order order = new(Guid.NewGuid(), guest.MemberId, kind, title, HeldUntil(sale.Cart))
            {
                TipCents = tipCents,
                Sale = sale,
                Wish = wish,
            };
            Show(order);
            _orders[order.Token] = order;
            LogHeld(log, order.Token, kind);
            sale = null;
            return new OrderOutcome(order, null);
        }
        catch (SiteRefusal ex)
        {
            LogRefused(log, ex.Code);
            return OrderOutcome.Refused(ex.Code);
        }
        catch (RpcException ex)
        {
            // Post closed (post_closed), shift reopening (service_shift_reopening), location taken (location_taken)...
            return OrderOutcome.Refused(Refused(ex));
        }
        finally
        {
            if (sale is not null) await CancelCartAsync(page, sale.CartId).ConfigureAwait(false);
        }
    }

    private async Task<OrderOutcome> PayingAsync(Guid token, GuestSession guest, Func<PageContract, Order, Task> pay, CancellationToken ct)
    {
        if (Find(token, guest) is not { } order) return OrderOutcome.Refused("order_unknown");
        // Order opened before the post closed: it is paid while held, like a sale begun at the counter.
        if (post.Contract is not { } contract || !post.IsLinked) return OrderOutcome.Refused("store_closed");
        PageContract page = contract.In(SiteLanguage.Current);
        await order.Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (order.State == OrderState.Paid) return new OrderOutcome(order, null);
            if (order.Unconfirmed)
            {
                await SettleFateAsync(page, order).ConfigureAwait(false);
                if (order.State == OrderState.Paid) return new OrderOutcome(order, null);
                if (order.Unconfirmed) return OrderOutcome.Refused(SaleUnconfirmed);
            }
            if (order.State == OrderState.Cancelled || clock.GetUtcNow().UtcDateTime > order.HeldUntil) return OrderOutcome.Refused("order_expired");
            // Signed in again since the order was opened: the sale is closed by their session of now.
            if (order.Sale is { Payment: null, FinalizeKey: null } open && open.GuestToken != guest.Token) await AttachAsync(page, open, guest, ct).ConfigureAwait(false);
            await pay(page, order).ConfigureAwait(false);
            Paid(order);
            return new OrderOutcome(order, null);
        }
        catch (SiteRefusal ex)
        {
            LogRefused(log, ex.Code);
            await LeavePaymentAsync(page, order).ConfigureAwait(false);
            return OrderOutcome.Refused(ex.Code);
        }
        catch (RpcException ex)
        {
            // Link down: nothing says the payment failed; its keys stay, the next try does not pay twice.
            if (Refusal.Of(ex).LinkDown) return OrderOutcome.Refused(Refused(ex));
            if (order.Sale is { } sale && (Refusal.Of(ex).Code == SaleUnconfirmed
                || (ex.StatusCode == StatusCode.NotFound && await GoneAsync(page, sale).ConfigureAwait(false))))
            {
                // The server's answer was lost, or the cart is gone: only the post knows if the sale is recorded.
                sale.Unconfirmed = true;
                await SettleFateAsync(page, order).ConfigureAwait(false);
                if (order.State == OrderState.Paid) return new OrderOutcome(order, null);
                if (order.Unconfirmed) return OrderOutcome.Refused(SaleUnconfirmed);
                if (!await GoneAsync(page, sale).ConfigureAwait(false)) return OrderOutcome.Refused(null);
                // The post abandoned the sale: its nights or hours are already released.
                LogRefused(log, "order_expired");
                order.State = OrderState.Cancelled;
                order.FinishedAt = clock.GetUtcNow().UtcDateTime;
                return OrderOutcome.Refused("order_expired");
            }
            string? code = Refused(ex);
            await LeavePaymentAsync(page, order).ConfigureAwait(false);
            // Card that does not pay everything: the post names it with its balance and the amount due.
            return code == "card_balance_insufficient"
                ? OrderOutcome.Refused(code) with { Shown = page.Refusals.Explain(ex) }
                : OrderOutcome.Refused(code);
        }
        finally
        {
            order.Gate.Release();
        }
    }

    private void Paid(Order order)
    {
        order.State = OrderState.Paid;
        order.FinishedAt = clock.GetUtcNow().UtcDateTime;
        LogSold(log, order.InvoiceNumbers, order.Total.Cents);
    }

    /// <summary>
    /// Asks the post what became of a payment without an answer (<c>HistoryRecoveryService.GetDocumentOutcome</c>). Recorded: the
    /// order is paid. Not recorded: the cart is open again under the same id, with its payment. Otherwise nothing changes.
    /// </summary>
    private async Task SettleFateAsync(PageContract page, Order order)
    {
        if (order.Sale is not { } sale) return;
        try
        {
            HistoryDocumentOutcome outcome = await page.Client.HistoryRecovery.GetDocumentOutcomeAsync(
                new HistoryDocumentOutcomeRequest { DocumentId = sale.CartId }, cancellationToken: CancellationToken.None).ResponseAsync.ConfigureAwait(false);
            if (outcome is { State: HistoryDocumentState.Recorded, Transaction: { } sold })
            {
                sale.Unconfirmed = false;
                order.InvoiceNumbers.Add(sold.ReceiptNumber);
                Show(order);
                Paid(order);
            }
            else if (outcome.State == HistoryDocumentState.NotRecorded)
            {
                sale.Unconfirmed = false;
                // The payment sent goes again as it was; a Camping Card or a free order starts over.
                if (sale.Payment is null) await LeavePaymentAsync(page, order).ConfigureAwait(false);
            }
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            // Neither recorded nor kept by the post: no sale was made of this cart.
            sale.Unconfirmed = false;
        }
        catch (RpcException ex)
        {
            _ = Refused(ex);
        }
    }

    /// <summary>
    /// Gives the order back: its payments are removed, then its sale is cancelled. A payment or a closing sent without an answer
    /// is settled first; paid or still unknown, the order is not given back.
    /// </summary>
    private async Task GiveBackAsync(PageContract page, Order order)
    {
        if (order.Sale is { } sent && (sent.Unconfirmed || sent.Payment is not null || sent.FinalizeKey is not null))
        {
            sent.Unconfirmed = true;
            await SettleFateAsync(page, order).ConfigureAwait(false);
            if (order.State != OrderState.Held || order.Unconfirmed) return;
        }
        if (order.Sale is { } sale)
        {
            await LeavePaymentAsync(page, order).ConfigureAwait(false);
            await CancelCartAsync(page, sale.CartId).ConfigureAwait(false);
        }
        order.State = OrderState.Cancelled;
        order.FinishedAt = clock.GetUtcNow().UtcDateTime;
    }

    /// <summary>
    /// Takes the payment by the typed card and completes the sale in the same call; the delivery tip is added first
    /// when the method takes one. A payment already sent goes again as it was: the card named is the one that paid.
    /// </summary>
    private static async Task TenderAndFinalizeAsync(PageContract page, Order order, PaymentMethodInfo method, string reference, long tipCents, CancellationToken ct)
    {
        OrderCart sale = order.Sale ?? throw new SiteRefusal("order_unknown");
        sale.Payment ??= await PreparePaymentAsync(page, sale, method, reference, tipCents, ct).ConfigureAwait(false);
        order.PaidWith = PaidBy(sale.Payment.Reference);
        PaymentResponse paid = await page.Client.Sales.ProcessPaymentAsync(sale.Payment, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
        if (paid.Cart is { } cart) sale.Cart = cart;
        if (paid.Question is not null || paid.Cancelled) throw new SiteRefusal("refused_by_extension");
        Transaction sold = paid.Transaction ?? await FinalizeAsync(page, sale, ct).ConfigureAwait(false);
        order.InvoiceNumbers.Add(sold.ReceiptNumber);
        Show(order);
    }

    /// <summary>The card of an approval, as the camper knows it: its last four digits.</summary>
    private static string PaidBy(string approval) => SiteLanguage.T($"carte ****{approval[^4..]}", $"card ****{approval[^4..]}");

    /// <summary>The sale goes to payment under the card's method, with the delivery tip when the method takes one.</summary>
    private static async Task<ProcessPaymentRequest> PreparePaymentAsync(
        PageContract page, OrderCart sale, PaymentMethodInfo method, string reference, long tipCents, CancellationToken ct)
    {
        await BeginPaymentAsync(page, sale, ct).ConfigureAwait(false);
        await ChangeAsync(sale, page.Client.Sales.SelectPaymentMethodAsync(
            new SelectPaymentMethodRequest { CartId = sale.CartId, MethodCode = method.Code }, cancellationToken: ct).ResponseAsync).ConfigureAwait(false);
        if (tipCents > 0 && method.TakesTip && !sale.Tipped && sale.Cart?.Lines.Any(l => l.ItemKind == TipKind) != true)
        {
            Product tip = await ProductAsync(page, new GetItemRequest { Sku = CampItems.TipSku }, "tip_product_missing", ct).ConfigureAwait(false);
            HashSet<string> before = [.. (sale.Cart?.Lines ?? []).Select(l => l.LineId)];
            // The website's label is written on the sale and the receipt; the English page keeps its own translation.
            await ChangeAsync(sale, page.Client.Billing.AddTipAsync(new BillingAddTipRequest
            {
                CartId = sale.CartId,
                Amount = new Money { Cents = tipCents, CurrencyCode = sale.Cart?.GrandTotal?.CurrencyCode ?? string.Empty },
                TipProductId = tip.ProductId,
                Label = DeliveryTip.French,
            }, cancellationToken: ct).ResponseAsync).ConfigureAwait(false);
            sale.Tipped = true;
            sale.NameOwn(l => !before.Contains(l.LineId), DeliveryTip);
        }
        return new ProcessPaymentRequest
        {
            CartId = sale.CartId,
            MethodCode = method.Code,
            Reference = reference,
            IdempotencyKey = NewKey(),
            FinalizeWhenPaid = true,
        };
    }

    /// <summary>
    /// The account invoices still open, paid together by the engine, each for its balance. An invoice that cannot be
    /// paid stops the settlement: those before it stay paid, the others are paid at the next try.
    /// </summary>
    private static async Task SettleAsync(PageContract page, Order order, string methodCode, string reference, CancellationToken ct)
    {
        List<string> left = [.. order.InvoiceIds.Where(id => !order.PaidInvoiceIds.Contains(id))];
        BillingPaySettlementRequest request = new() { MethodCode = methodCode, Reference = reference };
        request.InvoiceTransactionIds.Add(left);
        BillingPaySettlementResponse paid = await page.Client.Billing.PaySettlementAsync(request, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
        foreach (Transaction invoice in paid.PaidInvoices)
        {
            order.InvoiceNumbers.Add(invoice.ReceiptNumber);
            order.PaidInvoiceIds.Add(invoice.TransactionId);
        }
        int stoppedAt = paid.StoppedTransactionId.Length == 0 ? left.Count : left.IndexOf(paid.StoppedTransactionId);
        foreach (string settled in left.Take(stoppedAt < 0 ? 0 : stoppedAt)) order.PaidInvoiceIds.Add(settled);
        if (paid.StoppedTransactionId.Length > 0 || paid.StoppedCode.Length > 0)
        {
            throw new SiteRefusal(paid.StoppedCode.Length > 0 ? paid.StoppedCode : "sale_refused");
        }
    }

    /// <summary>The sale goes to payment, unless it is already there.</summary>
    private static async Task BeginPaymentAsync(PageContract page, OrderCart sale, CancellationToken ct)
    {
        if (sale.Cart is { Status: CartStatus.PaymentPending }) return;
        await ChangeAsync(sale, page.Client.Sales.BeginPaymentAsync(new BeginPaymentRequest { CartId = sale.CartId }, cancellationToken: ct).ResponseAsync).ConfigureAwait(false);
    }

    /// <summary>Records the paid sale; the same key goes again after a lost answer.</summary>
    private static async Task<Transaction> FinalizeAsync(PageContract page, OrderCart sale, CancellationToken ct)
    {
        sale.FinalizeKey ??= NewKey();
        TransactionResponse closed = await page.Client.Sales.FinalizeTransactionAsync(
            new FinalizeRequest { CartId = sale.CartId, IdempotencyKey = sale.FinalizeKey }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
        if (closed.Cart is { } open) sale.Cart = open;
        return closed.Transaction ?? throw new SiteRefusal("refused_by_extension");
    }

    /// <summary>
    /// Puts the stay in the cart, composed and priced by the engine; returns its label in both languages, as the engine
    /// names the line (« A-04 Site A-04: 2 nights, ... »).
    /// </summary>
    private static async Task<SiteText> AddStayAsync(
        SiteContract contract, PageContract page, OrderCart sale, StayLocation location, StayWindow window, int? party, CancellationToken ct)
    {
        string stayId = ContractIds.Text(Guid.CreateVersion7());
        StayAddRequest request = new() { CartId = sale.CartId, LocationId = location.LocationId, Window = window, StayId = stayId };
        if (party is { } size) request.PartySize = size;
        await ChangeAsync(sale, page.Client.Sales.AddStayAsync(request, cancellationToken: ct).ResponseAsync).ConfigureAwait(false);
        await NameLinesAsync(contract, sale, ct).ConfigureAwait(false);
        return sale.LabelOf(l => l.Stay?.StayId == stayId, new SiteText(location.DisplayName, location.DisplayName));
    }

    /// <summary>
    /// Names of the lines in both languages: the cart read in French and in English (<c>GetCart</c> with
    /// <c>locale</c>), since the answer to a gesture keeps the language of the add. To read again after each gesture
    /// that adds a line the engine names.
    /// </summary>
    private static async Task NameLinesAsync(SiteContract contract, OrderCart sale, CancellationToken ct)
    {
        Cart french = await CartInAsync(contract.French, sale, ct).ConfigureAwait(false);
        Cart english = await CartInAsync(contract.English, sale, ct).ConfigureAwait(false);
        sale.Name(french, english);
    }

    private static async Task<Cart> CartInAsync(PageContract page, OrderCart sale, CancellationToken ct)
    {
        CartResponse read = await page.Client.Sales.GetCartAsync(
            new GetCartRequest { CartId = sale.CartId, Locale = page.Culture.Name }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
        return read.Cart ?? new Cart();
    }

    /// <summary>
    /// Location of the post's plan rented by the asked unit, named in French; refusal <c>location_unknown</c>
    /// otherwise.
    /// </summary>
    private static async Task<StayLocation> LocationAsync(SiteContract contract, long locationId, StayBookingUnit unit, CancellationToken ct)
    {
        string id = ContractIds.Text(locationId);
        StayLocationPlan plan = await contract.French.Client.Stay.GetLocationPlanAsync(
            new StayLocationPlanRequest { Locale = contract.French.Culture.Name }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
        return plan.Locations.FirstOrDefault(l => l.LocationId == id && l.BookingUnit == unit) ?? throw new SiteRefusal("location_unknown");
    }

    /// <summary>
    /// Catalogue item named in the language of <paramref name="page"/>; not found: refusal <paramref name="missing"/>.
    /// </summary>
    private static async Task<Product> ProductAsync(PageContract page, GetItemRequest lookup, string missing, CancellationToken ct)
    {
        GetItemRequest asked = lookup.Clone();
        asked.Locale = page.Culture.Name;
        try
        {
            return await page.Client.Catalog.GetItemAsync(asked, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            throw new SiteRefusal(missing);
        }
    }

    /// <summary>
    /// Card on sale and its tier (purchase, or reload for <paramref name="recharge"/>), named in the language of
    /// <paramref name="page"/>; null when either is not offered.
    /// </summary>
    private static async Task<(CustomerCardOffer Offer, CustomerCardTier Tier)?> OfferAsync(PageContract page, string productId, string tierId, bool recharge, CancellationToken ct)
    {
        CustomerCardOffersResponse offers = await page.Client.CustomerCard.ListCardOffersAsync(new CustomerCardOffersRequest(), cancellationToken: ct).ResponseAsync
            .ConfigureAwait(false);
        if (offers.Items.FirstOrDefault(o => o.ProductId == productId) is not { } offer) return null;
        CustomerCardTier? tier = (recharge ? offer.RechargeTiers : offer.PurchaseTiers).FirstOrDefault(t => t.TierId == tierId);
        return tier is null ? null : (offer, tier);
    }

    /// <summary>
    /// The camper's account: the cards that can pay (<c>cards</c>) and all the active ones (<c>all_cards</c>). Read by their session,
    /// never by their number alone: for a session it no longer knows, the server then says so instead of giving an empty account.
    /// </summary>
    private static async Task<BillingAccount> CampAccountAsync(PageContract page, GuestSession guest, CancellationToken ct)
        => await page.Client.CustomerAccount.GetBillingAccountAsync(
            new CustomerBillingAccountRequest { Token = guest.Token }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);

    private static async Task<Stay?> StayOfAsync(SiteContract contract, Guid memberId, CancellationToken ct)
    {
        StayCurrentResponse current = await contract.Client.Stay.GetCurrentStayAsync(
            new StayCurrentRequest { MemberId = ContractIds.Text(memberId) }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
        return current.Stay;
    }

    /// <summary>
    /// A gesture on the cart: its state is kept. Nobody answers an extension's question on the website: the gesture is
    /// refused.
    /// </summary>
    private static async Task ChangeAsync(OrderCart sale, Task<CartResponse> call)
    {
        CartResponse response = await call.ConfigureAwait(false);
        if (response.Cart is { } cart) sale.Cart = cart;
        if (response.Question is not null || response.Cancelled) throw new SiteRefusal("refused_by_extension");
    }

    /// <summary>
    /// Lines and totals as the engine gives them: each line before taxes, its child lines included
    /// (<c>CartLine.shown_subtotal</c>); nothing is added up here.
    /// </summary>
    private static void Show(Order order)
    {
        if (order.Sale is not { Cart: { } cart } sale) return;
        order.Lines = [.. cart.Lines.Where(l => l.ParentLineId.Length == 0).Select(l => new OrderLine(
            sale.Labels.GetValueOrDefault(l.LineId) ?? new SiteText(l.DisplayName, l.DisplayName), ScreenFormat.Units(l.Quantity), l.ShownSubtotal ?? new Money()))];
        order.Subtotal = cart.Subtotal ?? new Money();
        order.Discount = cart.DiscountTotal ?? new Money();
        order.Tax = cart.TaxTotal ?? new Money();
        order.Total = cart.GrandTotal ?? new Money();
    }

    /// <summary>How long the order is held; sooner when the post will abandon the sale before.</summary>
    private DateTime HeldUntil(Cart? cart)
    {
        DateTime held = clock.GetUtcNow().UtcDateTime.AddMinutes(options.Value.HoldMinutes);
        return cart?.SaleAbandonsAt?.ToDateTime() is { } abandons && abandons < held ? abandons : held;
    }

    /// <summary>Leaves the payment: the payments entered are removed, the sale can be paid again.</summary>
    private async Task LeavePaymentAsync(PageContract page, Order order)
    {
        if (order.Sale is not { } sale) return;
        sale.Payment = null;
        sale.FinalizeKey = null;
        if (sale.Cart is not { Status: CartStatus.PaymentPending }) return;
        try
        {
            CartResponse left = await page.Client.Sales.CancelPaymentAsync(new GetCartRequest { CartId = sale.CartId }, cancellationToken: CancellationToken.None).ResponseAsync
                .ConfigureAwait(false);
            if (left.Cart is { } cart) sale.Cart = cart;
        }
        catch (RpcException ex)
        {
            LogCancelFailed(log, ex);
        }
    }

    /// <summary>
    /// The cart no longer exists on the post (abandoned, cancelled); false when it does or when the post does not
    /// answer.
    /// </summary>
    private static async Task<bool> GoneAsync(PageContract page, OrderCart sale)
    {
        try
        {
            await page.Client.Sales.GetCartAsync(new GetCartRequest { CartId = sale.CartId }, cancellationToken: CancellationToken.None).ResponseAsync.ConfigureAwait(false);
            return false;
        }
        catch (RpcException ex)
        {
            return ex.StatusCode == StatusCode.NotFound;
        }
    }

    private async Task CancelCartAsync(PageContract page, string cartId)
    {
        try
        {
            await page.Client.Sales.CancelSaleAsync(new GetCartRequest { CartId = cartId }, cancellationToken: CancellationToken.None).ResponseAsync.ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            LogCancelFailed(log, ex);
        }
    }

    /// <summary>Code of a refusal from the post, logged; post unreachable: <c>store_closed</c>.</summary>
    private string? Refused(RpcException ex)
    {
        Refusal refusal = Refusal.Of(ex);
        if (refusal.LinkDown)
        {
            LogUnreachable(log, ex);
            return "store_closed";
        }
        LogRefused(log, refusal.Code);
        // The website only names a customer by their session: not linked to them means the server no longer knows it.
        return refusal.Code == "sale_member_not_linked" ? SessionExpired : refusal.Code.Length > 0 ? refusal.Code : null;
    }

    private static string Iso(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string NewKey() => Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);

    /// <summary>Cancels the orders not paid in time and forgets those finished two hours ago.</summary>
    protected override ILogger LoopLogger => log;

    protected override async Task RunAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken).ConfigureAwait(false);
            await ExpireAsync(stoppingToken).ConfigureAwait(false);
        }
    }

    /// <summary>Expired orders give their cart back; those finished two hours ago are forgotten.</summary>
    private async Task ExpireAsync(CancellationToken ct)
    {
        DateTime now = clock.GetUtcNow().UtcDateTime;
        foreach (Order order in _orders.Values)
        {
            if (order.State == OrderState.Held && now > order.HeldUntil && post.Contract is { } contract)
            {
                await order.Gate.WaitAsync(ct).ConfigureAwait(false);
                try
                {
                    if (order.State == OrderState.Held) await GiveBackAsync(contract.French, order).ConfigureAwait(false);
                }
                finally
                {
                    order.Gate.Release();
                }
            }
            else if (order.State != OrderState.Held && now - order.FinishedAt > KeepFinished)
            {
                _orders.TryRemove(order.Token, out _);
            }
        }
    }

    /// <summary>
    /// Rule of the website that refuses the order, or gesture the website cannot carry out, with its code.
    /// </summary>
    private sealed class SiteRefusal : InvalidOperationException
    {
        public SiteRefusal()
            : this("sale_refused")
        {
        }

        public SiteRefusal(string code)
            : base(code) => Code = code;

        public SiteRefusal(string code, Exception innerException)
            : base(code, innerException) => Code = code;

        public string Code { get; }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Website: order {Token} ({Kind}) held.")]
    private static partial void LogHeld(ILogger logger, Guid token, OrderKind kind);

    [LoggerMessage(Level = LogLevel.Information, Message = "Website: {Invoices} paid, {TotalCents} cents.")]
    private static partial void LogSold(ILogger logger, IEnumerable<string> invoices, long totalCents);

    [LoggerMessage(Level = LogLevel.Information, Message = "Website: refusal {Code}.")]
    private static partial void LogRefused(ILogger logger, string? code);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Website: its post is unreachable.")]
    private static partial void LogUnreachable(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Website: the sale could not be released.")]
    private static partial void LogCancelFailed(ILogger logger, Exception exception);
}

/// <summary>
/// Camp store items delivered to the site: sold by the unit, without the campground services (delivery, tokens, kayak)
/// or the card.
/// </summary>
internal static class DeliveryCatalog
{
    /// <summary>
    /// Item left out of the delivery, by its code and its category named in French (the company's language).
    /// </summary>
    public static bool Excluded(string? sku, string? categoryName)
        => sku is CampItems.DeliverySku or CampItems.TipSku || string.Equals(categoryName, "Services du camping", StringComparison.Ordinal)
            || !CampItems.StoreCategories.Contains(categoryName ?? string.Empty);
}
