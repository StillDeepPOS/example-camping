namespace StillDeep.Examples.Camping.Common;

/// <summary>Items the campground screens name by their code.</summary>
public static class CampItems
{
    /// <summary>Delivery to the site (one line per delivered order).</summary>
    public const string DeliverySku = "LIVRAISON";

    /// <summary>Delivery tip.</summary>
    public const string TipSku = "TIP";

    /// <summary>Admission to the nightclub for a visitor.</summary>
    public const string NightAdmissionSku = "ENTREE-SOIREE";

    /// <summary>Admission for a guest of the campground: the engine asks for a stay going on right now.</summary>
    public const string CamperAdmissionSku = "ENTREE-CAMPEUR";

    /// <summary>Coat check.</summary>
    public const string CoatCheckSku = "VESTIAIRE";

    /// <summary>
    /// Camp store categories (display name): a database shared with other examples holds other shop items that the
    /// campground does not sell.
    /// </summary>
    public static readonly IReadOnlyList<string> StoreCategories =
        ["Bois et feu", "Camping", "Épicerie", "Collations", "Boissons", "Bonbons en vrac", "Hygiène et soins", "Services du camping"];

    /// <summary>Categories of the nightclub's bar (display name).</summary>
    public static readonly IReadOnlyList<string> BarCategories = ["Bar"];
}
