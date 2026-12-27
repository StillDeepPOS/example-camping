using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using StillDeep.Examples.Camping.Common;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Website.Site;

/// <summary>
/// The website's contract in one page language: a client that asks for names in that language
/// (<c>x-display-locale</c>), the post's refusal texts in that language, formatting in the store's time, and the
/// campground map.
/// </summary>
internal sealed class PageContract : IDisposable
{
    private SitePlan? _plan;

    public PageContract(CallInvoker link, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        Culture = culture;
        Client = new IntelligenceClient(link);
        Client.DisplayLocale = culture.Name;
        Format = new ScreenFormat { Culture = culture };
    }

    public CultureInfo Culture { get; }

    /// <summary>Client of the post in the page's language, with the service shift held.</summary>
    public IntelligenceClient Client { get; }

    /// <summary>Texts of the post's refusal codes in the page's language; empty until the table is read.</summary>
    public RefusalTexts Refusals { get; } = new();

    /// <summary>Amounts and the store's wall times in the page's language.</summary>
    public ScreenFormat Format { get; }

    /// <summary>The refusal table has been read.</summary>
    public bool TextsRead => Refusals.Locale.Length > 0;

    /// <summary>Campground map named in the page's language, as last read; null until then.</summary>
    public SitePlan? Plan => Volatile.Read(ref _plan);

    /// <summary>Campground map in the page's language: the one already read, else read from the post.</summary>
    public async Task<SitePlan> PlanAsync(CancellationToken ct) => Plan ?? await ReadPlanAsync(ct);

    /// <summary>
    /// Campground map in the page's language, read from the post, which keeps its own
    /// (<c>StayService.GetLocationPlan</c>); an empty plan (post that has not read its locations yet) is not kept.
    /// </summary>
    public async Task<SitePlan> ReadPlanAsync(CancellationToken ct)
    {
        StayLocationPlan read = await Client.Stay.GetLocationPlanAsync(new StayLocationPlanRequest { Locale = Culture.Name }, cancellationToken: ct);
        SitePlan plan = new(read, Culture.Name);
        if (read.Locations.Count > 0) Volatile.Write(ref _plan, plan);
        return plan;
    }

    /// <summary>The link belongs to the post.</summary>
    public void Dispose() => Client.Dispose();
}

/// <summary>
/// The public contract on the direct link of the website's post: the service session followed (the shift goes with each
/// call), the link to the server, and the contract of each language (<see cref="French"/>, <see cref="English"/>).
/// Pages are rendered without a circuit: nothing is delivered on a UI thread, the state is read when a page asks for
/// it.
/// </summary>
internal sealed class SiteContract : IAsyncDisposable
{
    private readonly IntelligenceClient _client;
    private readonly Action<Exception> _fault;
    private readonly List<IDisposable> _follows = [];
    private SessionFeed? _session;
    private EventFeed? _register;
    private SessionState _state = new();
    private volatile HostLinkState _link;
    private volatile bool _zoned;

    private SiteContract(IntelligenceClient client, Action<Exception> fault, CallInvoker link)
    {
        _client = client;
        _fault = fault;
        French = new PageContract(link, SiteLanguage.French);
        English = new PageContract(link, SiteLanguage.English);
    }

    /// <summary>Client of the post, in the company's language, with the service shift held.</summary>
    public IntelligenceClient Client => _client;

    /// <summary>The contract of a page in French.</summary>
    public PageContract French { get; }

    /// <summary>The contract of a page in English.</summary>
    public PageContract English { get; }

    /// <summary>Latest state of the service session; empty before the first read.</summary>
    public SessionState State => Volatile.Read(ref _state);

    /// <summary>Post linked to the server (slow or uncertain link included).</summary>
    public bool IsLinked => LinkWords.Connected(_link);

    /// <summary>Selling is possible: post linked and within its opening hours.</summary>
    public bool IsOpen => IsLinked && State.Opening is not { Open: false };

    /// <summary>Service shift held by the session (opened and rolled over by the post).</summary>
    public bool ShiftOpen => State.Shift is { Status: ShiftStatus.Open };

    /// <summary>The contract of a page's language: English, else French.</summary>
    public PageContract In(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return culture.TwoLetterISOLanguageName == "en" ? English : French;
    }

    /// <summary>
    /// Opens the post's contract: follows the session (service shift on each call) and the link, reads the refusal
    /// texts of both languages and the store's time zone. A read that fails keeps its default value and goes to
    /// <paramref name="fault"/>; it is done again when the link is back.
    /// </summary>
    public static async Task<SiteContract> OpenAsync(CallInvoker link, Action<Exception> fault, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentNullException.ThrowIfNull(fault);
        SiteContract contract = new(new IntelligenceClient(link), fault, link);
        contract._session = SessionFeed.Start(contract._client, new SessionFeedOptions { Fault = fault, BindShiftId = true });
        contract._follows.Add(contract._session.Listen(contract.FollowAsync));
        contract._register = EventFeed.Start(contract._client, new SubscribeRequest { Kinds = { EventKindFilter.Register } }, contract.OnRegisterAsync,
            new EventFeedOptions { Fault = fault, Resumed = () => contract.ResumedAsync(CancellationToken.None) });
        await contract.ReadLinkAsync(ct);
        await contract.ReadTextsAsync(ct);
        await contract.ReadZoneAsync(ct);
        return contract;
    }

    /// <summary>
    /// The session takes the post's service shift: the post then rolls it over and reopens it by itself. Post closed,
    /// the session holds the service account without a shift, and the shift opened at opening time joins it.
    /// </summary>
    public async Task<SessionState> OpenServiceSessionAsync(CancellationToken ct)
    {
        SessionState state = await _client.Session.OpenServiceSessionAsync(new SessionOpenServiceRequest(), cancellationToken: ct);
        await FollowAsync(state);
        return state;
    }

    /// <summary>The store's wall time of a UTC instant; the instant itself until the zone is read.</summary>
    public DateTime Wall(DateTime utc) => French.Format.Wall(Timestamp.FromDateTime(DateTime.SpecifyKind(utc, DateTimeKind.Utc)));

    /// <summary>The store's wall time of a UTC instant, the zone read again if it is not known yet.</summary>
    public async Task<DateTime> WallAsync(DateTime utc, CancellationToken ct)
    {
        if (!_zoned) await ReadZoneAsync(ct);
        return Wall(utc);
    }

    /// <summary>
    /// UTC instant of a wall time of the store, by the post's rules (<c>SessionClockService.ToUtc</c>). Refusal
    /// <c>post_zones_unknown</c> until the post has read its zones.
    /// </summary>
    public async Task<DateTime> UtcOfAsync(DateTime wall, CancellationToken ct)
    {
        SessionToUtcResponse answer = await _client.SessionClock.ToUtcAsync(new SessionToUtcRequest
        {
            Walls = { wall.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture) },
            Source = SessionTimeSource.Post,
        }, cancellationToken: ct);
        return answer.Instants[0].ToDateTime();
    }

    /// <summary>
    /// The post reads its location plan again from the server (prices, new locations, capacities), then each language
    /// reads its own. Server unreachable: <see cref="RpcException"/>, and the plans already read stay.
    /// </summary>
    public async Task ReloadPlanAsync(CancellationToken ct)
    {
        await _client.Stay.GetLocationPlanAsync(new StayLocationPlanRequest { Reload = true }, cancellationToken: ct);
        await French.ReadPlanAsync(ct);
        await English.ReadPlanAsync(ct);
    }

    private Task FollowAsync(SessionState state)
    {
        if (state.Revision < State.Revision) return Task.CompletedTask;
        Volatile.Write(ref _state, state);
        string? shiftId = state.Shift is { ShiftId.Length: > 0 } held ? held.ShiftId : null;
        _client.ShiftId = shiftId;
        French.Client.ShiftId = shiftId;
        English.Client.ShiftId = shiftId;
        return Task.CompletedTask;
    }

    private async Task OnRegisterAsync(Event received)
    {
        switch (received.PayloadCase)
        {
            case Event.PayloadOneofCase.RegisterLinkChanged:
                _link = LinkWords.StateOf(received.RegisterLinkChanged.State, _link);
                break;
            case Event.PayloadOneofCase.RegisterClockChanged:
                await ReadZoneAsync(CancellationToken.None);
                break;
        }
    }

    /// <summary>Feed back: the link is read again, and what could not be read at opening.</summary>
    private async Task ResumedAsync(CancellationToken ct)
    {
        await ReadLinkAsync(ct);
        if (!French.TextsRead || !English.TextsRead) await ReadTextsAsync(ct);
        if (!_zoned) await ReadZoneAsync(ct);
    }

    private async Task ReadLinkAsync(CancellationToken ct)
    {
        try
        {
            SyncStatus status = await _client.Sync.GetSyncStatusAsync(new GetSyncStatusRequest(), cancellationToken: ct);
            _link = status.Link;
        }
        catch (RpcException ex)
        {
            _fault(ex);
        }
    }

    private async Task ReadTextsAsync(CancellationToken ct)
    {
        foreach (PageContract page in new[] { French, English })
        {
            try
            {
                await page.Refusals.LoadAsync(page.Client, page.Culture.Name, ct);
            }
            catch (RpcException ex)
            {
                _fault(ex);
            }
        }
    }

    /// <summary>
    /// The post's time zone (else the server's) with the engine's rules, for both languages; unknown, it will be read
    /// again.
    /// </summary>
    private async Task ReadZoneAsync(CancellationToken ct)
    {
        try
        {
            SessionClock clock = await _client.SessionClock.GetClockAsync(new SessionClockRequest(), cancellationToken: ct);
            string zone = clock.PostZone.Length > 0 ? clock.PostZone : clock.ServerZone;
            if (!clock.ZonesKnown || zone.Length == 0) return;
            SessionZoneRulesResponse answer = await _client.SessionClock.GetZoneRulesAsync(new SessionZoneRulesRequest { Zones = { zone } }, cancellationToken: ct);
            if (answer.Rules.FirstOrDefault() is not { } rules) return;
            French.Format.Use(rules);
            English.Format.Use(rules);
            _zoned = true;
        }
        catch (RpcException ex)
        {
            _fault(ex);
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (IDisposable follow in _follows) follow.Dispose();
        if (_register is { } register) await register.DisposeAsync();
        if (_session is { } session) await session.DisposeAsync();
        French.Dispose();
        English.Dispose();
        _client.Dispose();
    }
}
