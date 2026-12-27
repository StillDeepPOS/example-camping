using System.Globalization;

namespace StillDeep.Examples.Camping.Common;

/// <summary>
/// Language of a shared text: without a culture, the campground's (French); an English culture gives English.
/// </summary>
public static class ScreenCulture
{
    /// <summary>Culture of the campground's posts, used by a shared text without a culture.</summary>
    private static readonly CultureInfo Post = CultureInfo.GetCultureInfo("fr-CA");

    public static bool IsEnglish(CultureInfo? culture) => culture?.TwoLetterISOLanguageName == "en";

    /// <summary>Amount in the screen's culture; the campground's without one.</summary>
    public static string Cents(long cents, CultureInfo? culture) => (cents / 100m).ToString("C", culture ?? Post);
}
