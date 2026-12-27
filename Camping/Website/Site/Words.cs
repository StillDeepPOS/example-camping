using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Website.Site;

/// <summary>
/// Shortcuts of the pages (<c>@using static</c>): text and amounts in the request's language (<see
/// cref="SiteLanguage"/>).
/// </summary>
internal static class Words
{
    /// <summary>The text in the page's language.</summary>
    public static string T(string french, string english) => SiteLanguage.T(french, english);

    /// <summary>An amount in the page's language: « $4.50 ».</summary>
    public static string Amount(Money? amount) => SiteLanguage.Money(amount);

    public static string Amount(long cents) => SiteLanguage.Cents(cents);
}
