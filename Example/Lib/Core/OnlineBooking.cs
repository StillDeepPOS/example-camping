using System.Collections.Concurrent;
using Grpc.Core;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;

namespace SimpleCamping.Core;

/// <summary>
/// Booking from the website. A website is a post like the others, with two differences: nobody signs in on it (its shift
/// opens by itself, <see cref="OpenAsync"/>), and it serves many visitors at once, so each booking has its own cart instead
/// of the one of <see cref="Sale"/>.
/// </summary>
public sealed class OnlineBooking(IntelligenceClient client)
{
    /// <summary>Payment method of the website in the demo data.</summary>
    private const string CardMethod = "card_web";

    /// <summary>The bookings held here, by cart, until they are paid or given back.</summary>
    private readonly ConcurrentDictionary<string, Held> _held = new(StringComparer.Ordinal);

    /// <summary>Opens the shift of the website, held by the post itself (<c>SessionService.OpenServiceSession</c>). Call once at start.</summary>
    public Task OpenAsync() => client.Session.OpenServiceSessionAsync(new SessionOpenServiceRequest()).ResponseAsync;

    /// <summary>
    /// Holds the nights for a guest: signs them in (<c>CustomerAccountService.SignIn</c>, the server checks the password),
    /// opens a cart in their name and adds the stay. The cart returned carries the taxes and the total to show before paying.
    /// </summary>
    public async Task<Cart> HoldAsync(string email, string password, string network, string locationId, DateTime arrival, DateTime departure, int people)
    {
        CustomerAccountSession guest = await client.CustomerAccount.SignInAsync(new CustomerSignInRequest
        {
            Email = email,
            Password = password,
            ClientNetwork = network,
        });
        string cartId = (await client.Sales.CreateCartAsync(new CreateCartRequest())).Cart.CartId;
        try
        {
            // The website has no employee rights: the guest's own session lets it attach this one customer. It stays open
            // until it expires: the payment reads the customer with it.
            await client.Sales.AssociateMemberAsync(new AssociateMemberRequest { CartId = cartId, MemberId = guest.MemberId, CustomerToken = guest.Token });
            CartResponse held = await client.Sales.AddStayAsync(new StayAddRequest
            {
                CartId = cartId,
                LocationId = locationId,
                Window = Stays.Nights(arrival, departure),
                PartySize = people,
            });
            _held[cartId] = new Held();
            return held.Cart;
        }
        catch (RpcException)
        {
            await CancelAsync(cartId);
            throw;
        }
    }

    /// <summary>The booking held by <see cref="HoldAsync"/>, or null when it is paid, given back or was never held here.</summary>
    public async Task<Cart?> HeldAsync(string cartId)
        => Holds(cartId) ? (await client.Sales.GetCartAsync(new GetCartRequest { CartId = cartId })).Cart : null;

    /// <summary>This booking is still held here: it can be paid, or its payment finished.</summary>
    public bool Holds(string? cartId) => cartId is not null && _held.ContainsKey(cartId);

    /// <summary>
    /// Pays the booking and completes the sale. <paramref name="charge"/> charges the card at your payment provider and returns its
    /// approval: StillDeep only records it. It runs once per booking: when an answer is lost or the sale cannot be completed yet,
    /// call this again and it goes on from there. Null when the payment is kept but the sale still waits (an extension asks a
    /// question that a website cannot answer).
    /// </summary>
    public async Task<Transaction?> PayAsync(string cartId, Func<Task<string>> charge)
    {
        ArgumentNullException.ThrowIfNull(charge);
        // Only a booking held here can be paid here, whatever the browser sends back.
        if (!_held.TryGetValue(cartId, out Held? booking)) throw new KeyNotFoundException(cartId);
        await booking.OneAtATime.WaitAsync();
        try
        {
            if (booking.Sold is not null) return booking.Sold;
            if (booking.Payment is null)
            {
                Cart cart = (await client.Sales.GetCartAsync(new GetCartRequest { CartId = cartId })).Cart;
                if (cart.Status != CartStatus.PaymentPending) await client.Sales.BeginPaymentAsync(new BeginPaymentRequest { CartId = cartId });
                await client.Sales.SelectPaymentMethodAsync(new SelectPaymentMethodRequest { CartId = cartId, MethodCode = CardMethod });
                booking.Payment = new ProcessPaymentRequest
                {
                    CartId = cartId,
                    MethodCode = CardMethod,
                    Reference = await charge(),
                    IdempotencyKey = Guid.CreateVersion7().ToString(),
                    FinalizeWhenPaid = true,
                };
            }
            try
            {
                // The same payment sent again returns its first answer: it is never taken twice.
                PaymentResponse paid = await client.Sales.ProcessPaymentAsync(booking.Payment);
                booking.Sold = paid.Transaction;
                if (booking.Sold is null && paid.Payment is not null)
                {
                    // Paid but not completed (server unreachable, refusal): completed here, or the refusal says why.
                    booking.Sold = (await client.Sales.FinalizeTransactionAsync(
                        new FinalizeRequest { CartId = cartId, IdempotencyKey = booking.ClosingKey })).Transaction;
                }
            }
            catch (RpcException ex) when (Refusal.Of(ex).Code == "sale_unconfirmed" || ex.StatusCode == StatusCode.NotFound)
            {
                // The server's answer was lost, or the cart left with the recorded sale: only the register knows. Still unknown,
                // the refusal goes up and the next try asks again.
                booking.Sold = await RecordedAsync(cartId);
                if (booking.Sold is null) throw;
            }
            if (booking.Sold is not null) _held.TryRemove(cartId, out _);
            return booking.Sold;
        }
        finally
        {
            booking.OneAtATime.Release();
        }
    }

    /// <summary>The sale of this cart when it is recorded (<c>HistoryRecoveryService.GetDocumentOutcome</c>); null when it is not, or not known yet.</summary>
    private async Task<Transaction?> RecordedAsync(string cartId)
    {
        try
        {
            HistoryDocumentOutcome outcome = await client.HistoryRecovery.GetDocumentOutcomeAsync(new HistoryDocumentOutcomeRequest { DocumentId = cartId });
            return outcome.State == HistoryDocumentState.Recorded ? outcome.Transaction : null;
        }
        catch (RpcException)
        {
            return null;
        }
    }

    /// <summary>Gives the nights back (<c>SalesService.CancelSale</c>). A booking left alone is also given back by the post after a while.</summary>
    public async Task CancelAsync(string cartId)
    {
        _held.TryRemove(cartId, out _);
        await client.Sales.CancelSaleAsync(new GetCartRequest { CartId = cartId });
    }

    /// <summary>What a booking keeps so that paying it again never charges nor records it twice.</summary>
    private sealed class Held
    {
        /// <summary>A double click waits for the first one.</summary>
        public SemaphoreSlim OneAtATime { get; } = new(1, 1);

        /// <summary>The payment sent, with the approval of the card.</summary>
        public ProcessPaymentRequest? Payment { get; set; }

        public string ClosingKey { get; } = Guid.CreateVersion7().ToString();

        public Transaction? Sold { get; set; }
    }
}
