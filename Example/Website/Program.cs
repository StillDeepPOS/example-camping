using Grpc.Core;
using SimpleCamping.Core;
using SimpleCamping.Website.Pages;

// The booking website. It is a post like the registers: StillDeep runs inside this process and talks to the server; the
// website has no database of its own. "--lang en" shows it in English.
Lang.Use(args);
await using StillDeepPost post = await StillDeepPost.StartAsync(Lang.Culture);

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(post);
builder.Services.AddRazorComponents();

WebApplication app = builder.Build();

// The website sells under a shift held by the post itself. Until the register opens it (server not ready, setting missing), the
// visitor and this console read the reason.
string? waiting = Lang.T("Le site démarre.", "The website is starting.");
_ = OpenAsync();
app.Use(async (context, next) =>
{
    if (Volatile.Read(ref waiting) is not { } reason)
    {
        await next();
        return;
    }
    context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
    context.Response.ContentType = "text/plain; charset=utf-8";
    await context.Response.WriteAsync(reason);
});
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>();
await app.RunAsync();

async Task OpenAsync()
{
    while (waiting is not null)
    {
        try
        {
            await post.Online.OpenAsync();
            Volatile.Write(ref waiting, null);
        }
        catch (RpcException ex)
        {
            Volatile.Write(ref waiting, Lang.T("Le site attend l'ouverture de son quart : ", "The website waits for its shift to open: ") + post.Explain(ex));
            await Console.Error.WriteLineAsync(waiting);
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }
}
