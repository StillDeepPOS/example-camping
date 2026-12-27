using System.Globalization;
using System.Security.Claims;
using Grpc.Core;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Networking;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace StillDeep.Examples.Camping.Website.Site;

/// <summary>
/// Camper signed in on the website, from their cookie (encrypted by ASP.NET data protection): id, name, and the session
/// token Server.Service issued to them.
/// </summary>
public sealed record GuestSession(Guid MemberId, string DisplayName, string Email, string Token)
{
    private const string TokenClaim = "camp_session";

    public static GuestSession? From(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true
            || !Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out Guid memberId)
            || user.FindFirstValue(TokenClaim) is not { Length: > 0 } token)
        {
            return null;
        }
        return new GuestSession(memberId, user.FindFirstValue(ClaimTypes.Name) ?? string.Empty, user.FindFirstValue(ClaimTypes.Email) ?? string.Empty, token);
    }

    public ClaimsPrincipal ToPrincipal()
        => new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, MemberId.ToString("D", CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Name, DisplayName),
                new Claim(ClaimTypes.Email, Email),
                new Claim(TokenClaim, Token),
            ], CookieAuthenticationDefaults.AuthenticationScheme));
}

/// <summary>
/// Sign-in of the campers through the website's post, on the contract (<c>CustomerAccountService</c>): the password is
/// checked by Server.Service, never here; the open session goes into the site's cookie.
/// </summary>
internal sealed partial class Guests(CampPost post, ILogger<Guests> log)
{
    public const int MaxEmailLength = 254;
    public const int MaxPasswordLength = 200;

    /// <summary>Signs the camper in; returns the refusal code, null when signed in.</summary>
    public async Task<string?> SignInAsync(HttpContext http, string email, string password, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(http);
        (GuestSession? guest, DateTimeOffset? expires, string? refused) = await OpenAsync(email, password, ClientNetwork.Of(http.Connection.RemoteIpAddress), ct)
            .ConfigureAwait(false);
        if (guest is null) return refused;
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, guest.ToPrincipal(), new AuthenticationProperties
        {
            IsPersistent = false,
            ExpiresUtc = expires,
        }).ConfigureAwait(false);
        LogSignedIn(log, guest.MemberId);
        return null;
    }

    public async Task SignOutAsync(HttpContext http, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(http);
        if (GuestSession.From(http.User) is { } guest && post.Contract is { } contract)
        {
            try
            {
                await contract.Client.CustomerAccount.SignOutAsync(new CustomerSignOutRequest { Token = guest.Token }, cancellationToken: ct).ResponseAsync
                    .ConfigureAwait(false);
            }
            catch (RpcException)
            {
                // The server session expires by itself.
            }
        }
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);
    }

    /// <summary>
    /// The server no longer knows the camper's session (expired, or the server restarted) and says so: the cookie goes too, and they
    /// sign in again, then come back to <paramref name="back"/>. False for any other refusal, and for none.
    /// </summary>
    public static async Task<bool> EndAsync(HttpContext http, NavigationManager navigation, string? refused, string back)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(navigation);
        if (refused != Bookings.SessionExpired) return false;
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        navigation.NavigateTo($"connexion?fin=1&retour={Uri.EscapeDataString(back)}");
        return true;
    }

    /// <summary>
    /// The camper's session opened on the server, with its end; else the refusal code: invalid input, post closed or
    /// unreachable (<c>store_closed</c>), the server's refusal by its code, two-factor sign-in the website does not do.
    /// </summary>
    internal async Task<(GuestSession? Guest, DateTimeOffset? ExpiresAt, string? Refused)> OpenAsync(string? email, string? password, string network, CancellationToken ct)
    {
        string address = (email ?? string.Empty).Trim();
        if (address.Length is 0 or > MaxEmailLength || !address.Contains('@', StringComparison.Ordinal)
            || string.IsNullOrEmpty(password) || password.Length > MaxPasswordLength)
        {
            return (null, null, "sign_in_invalid");
        }
        if (post.Contract is not { } contract) return (null, null, "store_closed");
        CustomerAccountSession session;
        try
        {
            session = await contract.Client.CustomerAccount.SignInAsync(new CustomerSignInRequest
            {
                Email = address,
                Password = password,
                ClientNetwork = network,
            }, cancellationToken: ct).ResponseAsync.ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            Refusal refusal = Refusal.Of(ex);
            return (null, null, refusal.LinkDown ? "store_closed" : refusal.Code.Length > 0 ? refusal.Code : "sign_in_refused");
        }
        if (session.SecondFactorRequired || session.EnrollRequired) return (null, null, "second_factor_unsupported");
        if (!ContractIds.TryGuid(session.MemberId, out Guid memberId)) return (null, null, "sign_in_refused");
        GuestSession guest = new(memberId, session.DisplayName, session.Email, session.Token);
        return (guest, session.ExpiresAt?.ToDateTimeOffset(), null);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Website: guest {MemberId} signed in.")]
    private static partial void LogSignedIn(ILogger logger, Guid memberId);
}
