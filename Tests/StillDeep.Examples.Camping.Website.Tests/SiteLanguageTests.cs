using Microsoft.AspNetCore.Http;
using StillDeep.Examples.Camping.Website.Site;

namespace StillDeep.Examples.Camping.Website.Tests;

/// <summary>The booking website speaks both languages: address, cookie, texts of an order, links; and what the sources say of it.</summary>
public sealed class SiteLanguageTests
{
    private const string Solution = "StillDeep.Examples.Camping.slnx";

    private static string Root()
    {
        DirectoryInfo? here = new(AppContext.BaseDirectory);
        while (here is not null && !File.Exists(Path.Combine(here.FullName, Solution))) here = here.Parent;
        return here?.FullName ?? throw new DirectoryNotFoundException("Root of the example not found.");
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(Root(), file));

    [Theory]
    [InlineData("en", "en-CA")]
    [InlineData("EN", "en-CA")]
    [InlineData("en-US", "en-CA")]
    [InlineData("fr", "fr-CA")]
    [InlineData("fr_CA", "fr-CA")]
    public void The_booking_site_reads_the_language_of_the_address(string value, string expected)
        => Assert.Equal(expected, SiteLanguage.Parse(value)?.Name);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("de")]
    [InlineData("english")]
    public void An_unknown_language_is_not_taken(string? value)
        => Assert.Null(SiteLanguage.Parse(value));

    [Fact]
    public void The_booking_site_is_in_english_by_default()
    {
        DefaultHttpContext http = new();
        Assert.Equal("en-CA", SiteLanguage.Resolve(http.Request, out bool fromQuery).Name);
        Assert.False(fromQuery);
    }

    [Fact]
    public void The_address_wins_over_the_cookie_and_the_cookie_is_kept_otherwise()
    {
        DefaultHttpContext asked = new();
        asked.Request.QueryString = new QueryString("?lang=fr");
        asked.Request.Headers.Cookie = $"{SiteLanguage.CookieName}=en";
        Assert.Equal("fr-CA", SiteLanguage.Resolve(asked.Request, out bool fromQuery).Name);
        Assert.True(fromQuery);

        DefaultHttpContext kept = new();
        kept.Request.Headers.Cookie = $"{SiteLanguage.CookieName}=fr";
        Assert.Equal("fr-CA", SiteLanguage.Resolve(kept.Request, out _).Name);
    }

    [Fact]
    public async Task The_language_asked_by_the_address_is_kept_in_a_cookie_under_the_site_path()
    {
        DefaultHttpContext http = new();
        http.Request.PathBase = "/reservation";
        http.Request.QueryString = new QueryString("?lang=fr");
        string? seen = null;
        await SiteLanguage.ApplyAsync(http, () =>
        {
            seen = System.Globalization.CultureInfo.CurrentUICulture.Name;
            return Task.CompletedTask;
        });
        Assert.Equal("fr-CA", seen);
        string cookie = http.Response.Headers.SetCookie.ToString();
        Assert.Contains($"{SiteLanguage.CookieName}=fr", cookie, StringComparison.Ordinal);
        Assert.Contains("path=/reservation", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("zone/4?arrivee=2026-11-08", "en", "zone/4?arrivee=2026-11-08&lang=en")]
    [InlineData("zone/4?lang=fr&arrivee=2026-11-08", "en", "zone/4?arrivee=2026-11-08&lang=en")]
    [InlineData("", "fr", "?lang=fr")]
    public void The_language_switch_keeps_the_page_and_its_query(string page, string code, string expected)
        => Assert.Equal(expected, SiteLanguage.WithLanguage(page, code));

    [Fact]
    public void The_footer_links_the_stilldeep_site_in_the_page_language()
    {
        System.Globalization.CultureInfo before = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentUICulture = SiteLanguage.English;
            Assert.Equal("https://stilldeeppos.com/", SiteLanguage.SiteIn("https://stilldeeppos.com/fr"));
            System.Globalization.CultureInfo.CurrentUICulture = SiteLanguage.French;
            Assert.Equal("https://stilldeeppos.com/fr", SiteLanguage.SiteIn("https://stilldeeppos.com/"));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = before;
        }
    }

    /// <summary>No page of the website formats in French only (PosFormat follows the post's culture, French).</summary>
    [Fact]
    public void No_page_of_the_booking_site_formats_in_french_only()
    {
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Root(), "Camping/Website", "Components"), "*.razor", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(file);
            Assert.DoesNotContain("PosFormat.Cents", text, StringComparison.Ordinal);
            Assert.DoesNotContain("PosFormat.Money", text, StringComparison.Ordinal);
            Assert.DoesNotContain("PosFormat.ProductPrice", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Post.PlanAsync", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_booking_site_has_a_language_switch_and_its_page_language()
    {
        Assert.Contains("class=\"lang\"", Read("Camping/Website/Components/Layout/MainLayout.razor"), StringComparison.Ordinal);
        Assert.Contains("<html lang=\"@SiteLanguage.Tag\">", Read("Camping/Website/Components/App.razor"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Unit of the engine's rates, as the example describes it to agents: the millionth (1,000,000 = 100%), not the basis point of
    /// finance. The taxes themselves come from the contract and are checked by the tests of the engine.
    /// </summary>
    [Fact]
    public void Tax_rates_are_millionths_of_the_amount()
    {
        Assert.Contains("millionths of the whole: 1,000,000 = 100%", Read("AGENTS.md"), StringComparison.Ordinal);
        Assert.Contains("GST 5% = 50,000, QST 9.975% = 99,750", Read("AGENTS.md"), StringComparison.Ordinal);
        Assert.DoesNotContain("are integer basis points", Read("AGENTS.md"), StringComparison.Ordinal);
    }

    /// <summary>
    /// An order made in English, then French chosen at the top of the page: its title and lines read in the language of the page
    /// (<see cref="SiteText"/>).
    /// </summary>
    [Fact]
    public void An_order_reads_in_the_language_of_the_page()
    {
        System.Globalization.CultureInfo before = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            SiteText text = new("Terrain A-04 : 1 nuit", "Site A-04: 1 night");
            System.Globalization.CultureInfo.CurrentUICulture = SiteLanguage.French;
            Assert.Equal("Terrain A-04 : 1 nuit", text.Shown);
            System.Globalization.CultureInfo.CurrentUICulture = SiteLanguage.English;
            Assert.Equal("Site A-04: 1 night", text.Shown);
            Assert.Equal(new SiteText("fr-CA", "en-CA"), SiteText.Of(c => c.Name));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = before;
        }
        Assert.Contains("@line.Label.Shown", Read("Camping/Website/Components/OrderSummary.razor"), StringComparison.Ordinal);
        Assert.Contains("@_order.Title.Shown", Read("Camping/Website/Components/Pages/OrderPage.razor"), StringComparison.Ordinal);
        Assert.Contains("@order.Title.Shown", Read("Camping/Website/Components/Pages/Thanks.razor"), StringComparison.Ordinal);
    }
}
