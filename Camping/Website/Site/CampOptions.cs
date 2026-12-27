namespace StillDeep.Examples.Camping.Website.Site;

/// <summary>
/// <c>Camping</c> section of the configuration (variables <c>Camping__PostId</c>,
/// <c>Camping__ServerAddress</c>...).
/// </summary>
internal sealed class CampOptions
{
    public const string Section = "Camping";

    public string Name { get; set; } = "StillDeep Camping";

    /// <summary>
    /// The website's <c>web_storefront</c> post, with its default employee (service shift); empty, the post is
    /// the one of <c>pos.json</c>.
    /// </summary>
    public Guid PostId { get; set; }

    public string ServerAddress { get; set; } = "http://localhost:50053";

    public string? ServerCertificateSha512 { get; set; }

    public string? SqlitePath { get; set; }

    /// <summary>Payment method of the cards typed on the website (no integrated terminal).</summary>
    public string PaymentMethodCode { get; set; } = Common.CampPayments.WebCardCode;

    /// <summary>How long the nights or hours of an order stay held before payment.</summary>
    public int HoldMinutes { get; set; } = 15;

    /// <summary>StillDeep's website, linked from the footer; /fr or / by language.</summary>
    public string SiteUrl { get; set; } = "https://stilldeeppos.com";

    /// <summary>Path the website is served under behind a relay; empty = at the root.</summary>
    public string? PathBase { get; set; }
}
