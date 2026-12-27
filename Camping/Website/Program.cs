using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StillDeep.Examples.Camping.Website.Components;
using StillDeep.Examples.Camping.Website.Site;

// The campground's booking website: map, stays, hall and courts, camper's account, Camping Card and delivery to the
// site, through the website's own post. No database, no connection string: everything goes through Server.Service.
// Pages are rendered on the server, in English or French (SiteLanguage).
CultureInfo french = CultureInfo.GetCultureInfo("fr-CA");
CultureInfo.DefaultThreadCurrentCulture = french;
CultureInfo.DefaultThreadCurrentUICulture = french;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 32 * 1024;
});
builder.Services.Configure<CampOptions>(builder.Configuration.GetSection(CampOptions.Section));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<StaticIntegrity>();
builder.Services.AddSingleton<CampPost>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<CampPost>());
builder.Services.AddSingleton<GuidePosition>();
builder.Services.AddSingleton<Guests>();
builder.Services.AddSingleton<Bookings>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Bookings>());
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(cookie =>
{
    cookie.Cookie.Name = "StillDeep.Camping";
    cookie.Cookie.HttpOnly = true;
    cookie.Cookie.SameSite = SameSiteMode.Lax;
    cookie.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    cookie.LoginPath = "/connexion";
    cookie.SlidingExpiration = false;
});
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRazorComponents();
builder.Services.AddHealthChecks().AddCheck<CampHealthCheck>("post");

WebApplication app = builder.Build();
if (app.Configuration.GetSection(CampOptions.Section).Get<CampOptions>()?.PathBase is { Length: > 1 } pathBase)
{
    // Behind a relay (loopback): the visitor's scheme, for redirects after a form is sent.
    app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto });
    app.UsePathBase(pathBase.TrimEnd('/'));
    app.UseRouting();
}
app.Use(async (context, next) =>
{
    // When the response starts, even after an error: the error handler clears the headers already set before rendering
    // /erreur, and this middleware, placed before it, does not run again.
    context.Response.OnStarting(() =>
    {
        SecurityHeaders.Apply(context.Response.Headers);
        return Task.CompletedTask;
    });
    await next(context).ConfigureAwait(false);
});
// Language of the request (English by default, ?lang=fr or the cookie): before the error pages, which follow it too.
app.Use((context, next) => SiteLanguage.ApplyAsync(context, () => next(context)));
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/erreur", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/introuvable", "?code={0}", createScopeForStatusCodePages: true);
app.MapStaticAssets();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapHealthChecks("/healthz");
app.MapPost("/guide/position", (GuideReading reading, GuidePosition position, CancellationToken ct) => position.PlaceAsync(reading, ct));
app.MapRazorComponents<App>();
await app.RunAsync().ConfigureAwait(false);

/// <summary>Security headers of every response.</summary>
internal static class SecurityHeaders
{
    public static void Apply(IHeaderDictionary headers)
    {
        // One script, the guiding one (guide.js): the rest of the website works without a script.
        headers.ContentSecurityPolicy = "default-src 'none'; script-src 'self'; connect-src 'self'; img-src 'self' data:; style-src 'self'; font-src 'self'; form-action 'self'; frame-ancestors 'none'; base-uri 'self'";
        headers["Permissions-Policy"] = "geolocation=(self), camera=(), microphone=(), payment=()";
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "same-origin";
    }
}

/// <summary>Healthy: post connected and service shift open; degraded otherwise (no booking possible).</summary>
internal sealed class CampHealthCheck(CampPost post) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        => Task.FromResult(post.IsOpen
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Degraded(post.Contract is null ? "The post has not started." : "Service shift closed or server unreachable."));
}
