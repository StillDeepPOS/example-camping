using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Shell;

/// <summary>Words of a stay and of a site, in the post's language; the state itself always comes from the engine.</summary>
public static class StayText
{
    /// <summary>A guest's stay, not a blocking (maintenance, closed, internal use).</summary>
    public static bool IsGuest(Stay stay)
    {
        ArgumentNullException.ThrowIfNull(stay);
        return stay.Kind == "customer";
    }

    /// <summary>The site of a stay as a notice names it: its code, else its name.</summary>
    public static string Where(Stay stay)
    {
        ArgumentNullException.ThrowIfNull(stay);
        return stay.LocationCode.Length > 0 ? stay.LocationCode : stay.LocationName;
    }

    /// <summary>« ven. 24 oct. 15 h au lun. 27 oct. 11 h », « Fri, Oct 24 3 PM to Mon, Oct 27 11 AM ».</summary>
    public static string Window(ScreenFormat format, Stay stay, Lang lang)
    {
        ArgumentNullException.ThrowIfNull(format);
        ArgumentNullException.ThrowIfNull(stay);
        ArgumentNullException.ThrowIfNull(lang);
        string pattern = lang.IsEnglish ? "ddd, MMM d h tt" : "ddd d MMM H 'h'";
        string start = format.Wall(stay.StartsAt).ToString(pattern, lang.Culture);
        if (stay.EndsAt is not { } ends) return lang.L($"depuis {start}", $"since {start}");
        string end = format.Wall(ends).ToString(pattern, lang.Culture);
        return lang.L($"{start} au {end}", $"{start} to {end}");
    }

    /// <summary>What the front desk expects of a stay today (<c>Stay.standing</c>); a blocking says its reason.</summary>
    public static string Standing(Stay stay, Lang lang)
    {
        ArgumentNullException.ThrowIfNull(stay);
        ArgumentNullException.ThrowIfNull(lang);
        return stay.Standing switch
        {
            StayStanding.Upcoming => lang.L("À venir", "Upcoming"),
            StayStanding.Arriving => lang.L("Arrivée attendue", "Expected"),
            StayStanding.Missed => lang.L("Ne s'est pas présenté", "Did not show up"),
            StayStanding.Staying => lang.L("Sur place", "On site"),
            StayStanding.Departing => lang.L("Part aujourd'hui", "Leaves today"),
            StayStanding.Overdue => lang.L("Départ en retard", "Late to leave"),
            StayStanding.Over => stay.Status switch
            {
                "cancelled" => lang.L("Annulé", "Cancelled"),
                "no_show" => lang.L("Ne s'est pas présenté", "Did not show up"),
                "conflict" => lang.L("En conflit", "In conflict"),
                _ => lang.L("Terminé", "Over"),
            },
            _ => stay.Kind switch
            {
                "maintenance" => lang.L("Entretien", "Maintenance"),
                "internal" => lang.L("Usage interne", "Internal use"),
                _ => lang.L("Fermé", "Closed"),
            },
        };
    }

    /// <summary>State of a site over the chosen period (<c>StayLocationState</c>).</summary>
    public static string State(StayLocationState state, Lang lang)
    {
        ArgumentNullException.ThrowIfNull(lang);
        return state switch
        {
            StayLocationState.Free => lang.L("Libre", "Free"),
            StayLocationState.Booked => lang.L("Réservé", "Booked"),
            StayLocationState.InHouse => lang.L("Occupé", "Occupied"),
            StayLocationState.Unspecified => lang.L("Pas encore lu", "Not read yet"),
            _ => lang.L("Fermé", "Closed"),
        };
    }

    /// <summary>Style class of a site's state, on the map and in the hour grid.</summary>
    public static string Style(StayLocationState state) => state switch
    {
        StayLocationState.Free => "free",
        StayLocationState.Booked => "booked",
        StayLocationState.InHouse => "inhouse",
        StayLocationState.Unspecified => "unread",
        _ => "blocked",
    };

    /// <summary>Who holds a site: the guest, else the reason of the blocking.</summary>
    public static string Who(Stay stay, Lang lang)
    {
        ArgumentNullException.ThrowIfNull(stay);
        return stay.MemberDisplayName.Length > 0 ? stay.MemberDisplayName : stay.Notes.Length > 0 ? stay.Notes : Standing(stay, lang);
    }

    /// <summary>« 4 personnes », « 1 person »; empty when the party is not given.</summary>
    public static string People(Stay stay, Lang lang)
    {
        ArgumentNullException.ThrowIfNull(stay);
        ArgumentNullException.ThrowIfNull(lang);
        return stay.HasPartySize ? lang.Count(stay.PartySize, "personne", "personnes", "person", "people") : string.Empty;
    }
}
