using System.Globalization;
using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Examples.Camping.Website.Site;

namespace StillDeep.Examples.Camping.Website.Tests;

/// <summary>
/// The guest on the website, through the contract (simulated link): sign-in by <c>CustomerAccountService</c> (a refusal given by
/// its code, an unreachable post said closed, two-factor accounts sent to the official site) and the account page (invoices,
/// whole Camping Cards read with the account, cards on sale) in the language of the page. No page is rendered.
/// </summary>
public sealed class GuestAccountTests
{
    private const string MemberText = "019a0000-0000-7000-8000-00000000a001";
    private static readonly Guid MemberId = Guid.Parse(MemberText, CultureInfo.InvariantCulture);

    private static readonly GuestSession Marie = new(MemberId, "Marie Tremblay", "marie@example.com", "token");

    private static Money Cents(long cents) => new() { Cents = cents, CurrencyCode = "CAD" };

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

    private static RpcException Refused(StatusCode status, string code)
        => new(new Status(status, "Text of the call."), new Metadata { { Refusal.FailureCodeTrailer, code } });

    [Fact]
    public async Task A_guest_signs_in_through_the_contractAsync()
    {
        FakeLink link = Site().Reply<CustomerSignInRequest, CustomerAccountSession>(request => new CustomerAccountSession
        {
            MemberId = MemberText,
            Token = "token",
            DisplayName = "Marie Tremblay",
            Email = request.Email,
            ExpiresAt = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTime(new DateTime(2026, 11, 14, 23, 0, 0, DateTimeKind.Utc)),
        });
        CampPost post = await OpenAsync(link);
        try
        {
            Guests guests = new(post, NullLogger<Guests>.Instance);

            (GuestSession? guest, DateTimeOffset? expires, string? refused) = await guests.OpenAsync("  marie@example.com ", "secret", "203.0.113.0/24", CancellationToken.None);

            Assert.Null(refused);
            Assert.Equal(new GuestSession(MemberId, "Marie Tremblay", "marie@example.com", "token"), guest);
            Assert.Equal(new DateTimeOffset(2026, 11, 14, 23, 0, 0, TimeSpan.Zero), expires);
            CustomerSignInRequest sent = Assert.Single(link.Requests<CustomerSignInRequest>());
            Assert.Equal(("marie@example.com", "secret", "203.0.113.0/24"), (sent.Email, sent.Password, sent.ClientNetwork));
        }
        finally
        {
            await CloseAsync(post);
        }
    }

    /// <summary>Invalid entry: nothing is sent. Refusal of the server: its code. Link down: post closed. Second factor: the official site.</summary>
    [Fact]
    public async Task A_refused_sign_in_gives_its_codeAsync()
    {
        int calls = 0;
        FakeLink link = Site().Reply<CustomerSignInRequest, CustomerAccountSession>(_ => ++calls switch
        {
            1 => throw Refused(StatusCode.FailedPrecondition, "invalid_credentials"),
            2 => throw Refused(StatusCode.Unavailable, "server_unreachable"),
            _ => new CustomerAccountSession { MemberId = MemberText, Token = "pending", SecondFactorRequired = true },
        });
        CampPost post = await OpenAsync(link);
        try
        {
            Guests guests = new(post, NullLogger<Guests>.Instance);

            Assert.Equal("sign_in_invalid", (await guests.OpenAsync("marie", "secret", string.Empty, CancellationToken.None)).Refused);
            Assert.Equal("invalid_credentials", (await guests.OpenAsync("marie@example.com", "wrong", string.Empty, CancellationToken.None)).Refused);
            Assert.Equal("store_closed", (await guests.OpenAsync("marie@example.com", "secret", string.Empty, CancellationToken.None)).Refused);
            (GuestSession? pending, _, string? second) = await guests.OpenAsync("marie@example.com", "secret", string.Empty, CancellationToken.None);

            Assert.Null(pending);
            Assert.Equal("second_factor_unsupported", second);
            Assert.Equal(3, link.Requests<CustomerSignInRequest>().Count);
        }
        finally
        {
            await CloseAsync(post);
        }
    }

    /// <summary>
    /// The account page: invoices and balance of the engine, the Camping Cards of the guest and their family read whole with the
    /// account (sharing, top-up; an empty card too, to top it up) and the cards on sale, in the language of the page, without
    /// reading each card again.
    /// </summary>
    [Fact]
    public async Task The_account_page_reads_the_whole_cards_with_the_account_in_the_page_languageAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.English;
        FakeLink link = Site()
            .Reply<CustomerBillingAccountRequest, BillingAccount>(_ => new BillingAccount
            {
                MemberId = MemberText,
                Balance = Cents(4500),
                Invoices = { new Reservation { TransactionId = "019a0000-0000-7000-8000-0000000b0041", Number = "RV5000041", BalanceDue = Cents(4500) } },
                Cards = { new Card { Barcode = "FC5000123", MemberId = MemberText, CurrentBalance = Cents(1500) } },
                AllCards =
                {
                    new Card
                    {
                        Barcode = "FC5000123", MemberId = MemberText, CurrentBalance = Cents(1500), SharedWithGroup = true, Rechargeable = true, TemplateProductId = "8",
                    },
                    new Card { Barcode = "FC5000124", MemberId = MemberText, CurrentBalance = Cents(0), Rechargeable = true, UnusableCode = "card_empty", TemplateProductId = "8" },
                },
            })
            .Reply<CustomerCardOffersRequest, CustomerCardOffersResponse>(_ => new CustomerCardOffersResponse
            {
                Items = { new CustomerCardOffer { ProductId = "8", DisplayName = "Camping Card" } },
            });
        CampPost post = await OpenAsync(link);
        Bookings bookings = new(post, Options.Create(new CampOptions()), TimeProvider.System, NullLogger<Bookings>.Instance);
        try
        {
            GuestAccount account = Assert.IsType<GuestAccount>((await bookings.GuestAccountAsync(Marie, CancellationToken.None)).Account);

            Assert.Equal(4500, account.Account.Balance.Cents);
            Assert.Equal(["FC5000123", "FC5000124"], account.Cards.Select(c => c.Barcode));
            Card card = account.Cards[0];
            Assert.True(card.SharedWithGroup && card.Rechargeable);
            Assert.Equal("8", card.TemplateProductId);
            Assert.Equal("card_empty", account.Cards[1].UnusableCode);
            Assert.Equal("Camping Card", Assert.Single(account.Offers).DisplayName);
            Assert.Empty(link.Requests<GetCardRequest>());
            Assert.Equal("token", Assert.Single(link.Requests<CustomerBillingAccountRequest>()).Token);
            Assert.Equal("en-CA", link.HeadersOf<CustomerBillingAccountRequest>().GetValue(IntelligenceClient.DisplayLocaleHeader));
            Assert.Equal("en-CA", link.HeadersOf<CustomerCardOffersRequest>().GetValue(IntelligenceClient.DisplayLocaleHeader));
        }
        finally
        {
            bookings.Dispose();
            await CloseAsync(post);
        }
    }

    [Fact]
    public async Task The_account_page_is_closed_when_the_post_does_not_answerAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = Site().Reply<CustomerBillingAccountRequest, BillingAccount>(_ => throw Refused(StatusCode.Unavailable, "server_unreachable"));
        CampPost post = await OpenAsync(link);
        Bookings bookings = new(post, Options.Create(new CampOptions()), TimeProvider.System, NullLogger<Bookings>.Instance);
        try
        {
            Assert.Equal((null, "store_closed"), await bookings.GuestAccountAsync(Marie, CancellationToken.None));
            Assert.Empty(link.Requests<CustomerCardOffersRequest>());
        }
        finally
        {
            bookings.Dispose();
            await CloseAsync(post);
        }
    }

    /// <summary>
    /// A session the server no longer knows (it restarted): the account and the stay say so. Read by the customer's number alone,
    /// the server gives an empty account and no stay, which the pages would show as « you owe nothing, you do not stay here ».
    /// </summary>
    [Fact]
    public async Task A_session_the_server_forgot_is_not_an_empty_accountAsync()
    {
        CultureInfo.CurrentUICulture = SiteLanguage.French;
        FakeLink link = Site()
            .Reply<BillingGetAccountRequest, BillingAccount>(_ => new BillingAccount())
            .Reply<StayCurrentRequest, StayCurrentResponse>(_ => new StayCurrentResponse())
            .Reply<CustomerBillingAccountRequest, BillingAccount>(_ => throw Refused(StatusCode.FailedPrecondition, "session_expired"))
            .Reply<CustomerAccountRequest, CustomerAccount>(_ => throw Refused(StatusCode.FailedPrecondition, "session_expired"));
        CampPost post = await OpenAsync(link);
        Bookings bookings = new(post, Options.Create(new CampOptions()), TimeProvider.System, NullLogger<Bookings>.Instance);
        try
        {
            Assert.Equal((null, Bookings.SessionExpired), await bookings.GuestAccountAsync(Marie, CancellationToken.None));
            Assert.Equal(new GuestStay(null, Bookings.SessionExpired), await bookings.CurrentStayAsync(Marie, CancellationToken.None));
        }
        finally
        {
            bookings.Dispose();
            await CloseAsync(post);
        }
    }

    /// <summary>« You do not stay here » is said once the server confirms the session; a stay found needs no second question.</summary>
    [Fact]
    public async Task No_stay_is_said_only_for_a_live_sessionAsync()
    {
        bool stays = false;
        FakeLink link = Site()
            .Reply<StayCurrentRequest, StayCurrentResponse>(_ => new StayCurrentResponse { Stay = stays ? new Stay { StayId = "s1" } : null })
            .Reply<CustomerAccountRequest, CustomerAccount>(_ => new CustomerAccount());
        CampPost post = await OpenAsync(link);
        Bookings bookings = new(post, Options.Create(new CampOptions()), TimeProvider.System, NullLogger<Bookings>.Instance);
        try
        {
            Assert.Equal(new GuestStay(null, null), await bookings.CurrentStayAsync(Marie, CancellationToken.None));
            Assert.Equal("token", Assert.Single(link.Requests<CustomerAccountRequest>()).Token);
            stays = true;
            Assert.Equal("s1", (await bookings.CurrentStayAsync(Marie, CancellationToken.None)).Stay?.StayId);
            Assert.Single(link.Requests<CustomerAccountRequest>());
        }
        finally
        {
            bookings.Dispose();
            await CloseAsync(post);
        }
    }
}
