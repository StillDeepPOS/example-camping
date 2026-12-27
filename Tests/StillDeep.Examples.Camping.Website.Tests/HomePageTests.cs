using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StillDeep.Examples.Camping.Website.Components.Pages;
using StillDeep.Examples.Camping.Website.Site;

namespace StillDeep.Examples.Camping.Website.Tests;

/// <summary>The first page, rendered on a simulated contract link.</summary>
public sealed class HomePageTests
{
    [Fact]
    public async Task A_visitor_who_comes_before_the_post_knows_the_time_gets_the_page()
    {
        FakeLink link = new();
        using CampPost post = new(Options.Create(new CampOptions()), NullLogger<CampPost>.Instance);
        await post.OpenContractAsync(link, CancellationToken.None);
        TaskCompletionSource answers = new(TaskCreationOptions.RunContinuationsAsynchronously);
        link.Held = answers.Task;
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton(post);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<Bookings>();
        services.AddSingleton(Options.Create(new CampOptions()));
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using HtmlRenderer renderer = new(provider, provider.GetRequiredService<ILoggerFactory>());

        string html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            HtmlRootComponent page = renderer.BeginRenderingComponent<Home>(ParameterView.Empty);
            answers.SetResult();
            await page.QuiescenceTask;
            return WebUtility.HtmlDecode(page.ToHtmlString());
        });

        Assert.Contains("name=\"arrivee\"", html, StringComparison.Ordinal);
        Assert.Contains("role=\"alert\"", html, StringComparison.Ordinal);
        await post.StopAsync(CancellationToken.None);
    }
}
