using System.Globalization;
using Grpc.Core;
using Microsoft.Extensions.Options;
using StillDeep.Examples.Camping.Common;
using StillDeep.Pos.Lib;
using StillDeep.Shared.Hosting;
using SessionState = StillDeep.Intelligence.Contracts.V1.SessionState;
using ShiftStatus = StillDeep.Intelligence.Contracts.V1.ShiftStatus;

namespace StillDeep.Examples.Camping.Website.Site;

/// <summary>
/// The website's post (<c>web_storefront</c>), linked in process: a post application (<see cref="PosApplication"/>)
/// started in the background, and the contract served on it (<see cref="Contract"/>), whose session holds the service
/// shift (<c>SessionService.OpenServiceSession</c>). The post rolls that shift over every day, closes it at closing
/// time and opens it again; the session follows by itself. Each order holds it through its cart (<see
/// cref="Bookings"/>). The campground map is read again every minute. Nobody signs in: the shift belongs to the post's
/// default employee.
/// </summary>
internal sealed partial class CampPost(IOptions<CampOptions> options, ILogger<CampPost> log) : ResilientBackgroundService
{
    private static readonly TimeSpan[] Backoff = [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2)];
    private static readonly TimeSpan PlanCheck = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan PlanRetry = TimeSpan.FromSeconds(5);

    private PosApplication? _app;
    private SiteContract? _contract;
    private bool _planRead;

    /// <summary>The contract of the website's post; null until the post has started.</summary>
    public SiteContract? Contract => Volatile.Read(ref _contract);

    /// <summary>
    /// Selling is possible: post linked to the server and within its opening hours (the contract's session).
    /// </summary>
    public bool IsOpen => Contract is { IsOpen: true };

    /// <summary>
    /// Post linked to Server.Service, open or not: an order already placed is paid or cancelled after closing while it
    /// is held (a sale that began is finished); only a new order requires <see cref="IsOpen"/>.
    /// </summary>
    public bool IsLinked => Contract is { IsLinked: true };

    /// <summary>Service shift held by the post's session (opened and rolled over by the post).</summary>
    public bool ShiftOpen => Contract is { ShiftOpen: true };

    /// <summary>
    /// Campground map named in the page's language (<see cref="SiteLanguage.Current"/>), from the contract
    /// (<c>StayService.GetLocationPlan</c>): the one last read, else read now. Null until the post has started, when it
    /// does not answer, or while its plan is still empty (locations not received yet): the page then says so.
    /// </summary>
    public async Task<SitePlan?> ShownPlanAsync(CancellationToken ct)
    {
        if (Contract is not { } contract) return null;
        try
        {
            SitePlan plan = await contract.In(SiteLanguage.Current).PlanAsync(ct).ConfigureAwait(false);
            return plan.Sites.Any() ? plan : null;
        }
        catch (RpcException ex) when (!ct.IsCancellationRequested)
        {
            LogUnreachable(log, ex.Status.Detail);
            return null;
        }
    }

    protected override ILogger LoopLogger => log;

    protected override async Task RunAsync(CancellationToken stoppingToken)
    {
        CampOptions camp = options.Value;
        // Loop resumed after a failure: the post already started stays, it is not opened again.
        PosApplication? app = Volatile.Read(ref _app);
        for (int attempt = 0; app is null && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                PosSettings post = Settings(camp);
                app = await PosApplication.StartAsync(post, ct: stoppingToken).ConfigureAwait(false);
                Volatile.Write(ref _app, app);
                LogStarted(log, post.ServerAddress);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                TimeSpan delay = Backoff[Math.Min(attempt, Backoff.Length - 1)];
                LogStartFailed(log, ex, (int)delay.TotalSeconds);
                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
        }
        if (app is null) return;
        // Loop resumed: the contract already open stays.
        if (Volatile.Read(ref _contract) is null) await OpenContractAsync(app, stoppingToken).ConfigureAwait(false);
        while (!stoppingToken.IsCancellationRequested && Contract is { } contract
            && !await OpenServiceSessionAsync(contract, stoppingToken).ConfigureAwait(false))
        {
            await Task.Delay(PlanRetry, stoppingToken).ConfigureAwait(false);
        }
        while (!stoppingToken.IsCancellationRequested)
        {
            if (Contract is { } contract) await ReadPlanAsync(contract, stoppingToken).ConfigureAwait(false);
            await Task.Delay(_planRead ? PlanCheck : PlanRetry, stoppingToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Settings of the post: its <c>pos.json</c>, like the other applications of this repository; a hosted website names its
    /// post and its server in the <c>Camping</c> section instead.
    /// </summary>
    private static PosSettings Settings(CampOptions camp)
    {
        PosSettings post = camp.PostId == Guid.Empty
            ? PosApplication.LoadSettings()
            : new()
            {
                PostId = camp.PostId.ToString("D", CultureInfo.InvariantCulture),
                ServerAddress = camp.ServerAddress,
                ServerCertificateSha512 = camp.ServerCertificateSha512 ?? string.Empty,
                SqlitePath = camp.SqlitePath ?? string.Empty,
                DevExtensions = ExampleExtensions.Dev,
            };
        post.PostLabel = camp.Name;
        post.PrintReceipts = false;
        post.AutoFinalize = false;
        post.HostedPost = true;
        return post;
    }

    /// <summary>
    /// The contract served on the post, opened once: service session followed, and the link to the server.
    /// </summary>
    private async Task OpenContractAsync(PosApplication app, CancellationToken ct)
    {
        CallInvoker link = (await app.Host.StartContractAsync(ct).ConfigureAwait(false)).Invoker;
        await OpenContractAsync(link, ct).ConfigureAwait(false);
    }

    /// <summary>The contract on the post's link: it serves the orders and the refusal texts of the pages.</summary>
    internal async Task OpenContractAsync(CallInvoker link, CancellationToken ct)
    {
        SiteContract contract = await SiteContract.OpenAsync(link, ex => LogContractFault(log, ex.Message), ct).ConfigureAwait(false);
        _contract = contract;
        Messages.Use(contract);
    }

    /// <summary>
    /// The session takes the post's service shift, once: the post then rolls it over and reopens it by itself. Post
    /// closed, the session holds the service account without a shift, and the shift opened at opening time joins it.
    /// False when the server has not answered yet: tried again in 5 s.
    /// </summary>
    private async Task<bool> OpenServiceSessionAsync(SiteContract contract, CancellationToken ct)
    {
        try
        {
            SessionState state = await contract.OpenServiceSessionAsync(ct).ConfigureAwait(false);
            LogShift(log, state.Shift is { Status: ShiftStatus.Open });
            return true;
        }
        catch (RpcException ex) when (!ct.IsCancellationRequested)
        {
            LogShiftDeferred(log, ex.Status.Detail);
            return false;
        }
    }

    /// <summary>
    /// The post reads its map again from the server (it keeps it for the orders), then the pages theirs in each
    /// language; server unreachable: tried again in 5 s, the maps already read stay.
    /// </summary>
    private async Task ReadPlanAsync(SiteContract contract, CancellationToken ct)
    {
        try
        {
            await contract.ReloadPlanAsync(ct).ConfigureAwait(false);
            _planRead = true;
        }
        catch (RpcException ex) when (!ct.IsCancellationRequested)
        {
            _planRead = false;
            LogUnreachable(log, ex.Status.Detail);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
        if (Interlocked.Exchange(ref _contract, null) is { } contract)
        {
            Messages.Use(null);
            await contract.DisposeAsync().ConfigureAwait(false);
        }
        if (Interlocked.Exchange(ref _app, null) is { } app)
        {
            await app.DisposeAsync().ConfigureAwait(false);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The website's post started on {Server}.")]
    private static partial void LogStarted(ILogger logger, string server);

    [LoggerMessage(Level = LogLevel.Error, Message = "The website's post did not start, trying again in {Seconds} s.")]
    private static partial void LogStartFailed(ILogger logger, Exception exception, int seconds);

    [LoggerMessage(Level = LogLevel.Information, Message = "Service shift of the website: open = {Open}.")]
    private static partial void LogShift(ILogger logger, bool open);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Service shift of the website not taken yet ({Reason}): trying again in 5 s.")]
    private static partial void LogShiftDeferred(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Website: Server.Service unreachable ({Reason}).")]
    private static partial void LogUnreachable(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Website: a contract read failed ({Reason}).")]
    private static partial void LogContractFault(ILogger logger, string reason);
}
