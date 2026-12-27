using Avalonia.Styling;
using StillDeep.Examples.Camping.Shell.Views;

namespace StillDeep.Examples.Camping.Shell;

/// <summary>
/// A post tab: its key (the French label, which <see cref="MainShell"/> looks for to open a sale, a customer or an invoice),
/// its label in the post's language, its icon (Theme/Icons.axaml), the type of its screen (its access rule is declared there)
/// and its factory.
/// </summary>
public sealed record PosTab(string Key, string Label, string Icon, Type View, Func<PosView> Create);

/// <summary>
/// The tabs of the campground's posts, each with its screen: a post keeps some, in its order (<see cref="PostDesign.Tabs"/>).
/// </summary>
public sealed class CampTabs(PosContext context)
{
    /// <summary>Kind of the items sold at the front desk, in the store and by the staff.</summary>
    public const string Shop = "boutique";

    /// <summary>Kind of the items sold at the nightclub: bar, admissions and coat check.</summary>
    public const string Bar = "restaurant";

    public PosContext Context { get; } = context;

    private string L(string french, string english) => Context.Lang.L(french, english);

    /// <summary>Map of the campground: state of each site for a period, booking, stays of a site.</summary>
    public PosTab Map => new("Plan", L("Plan", "Map"), "carte-plan", typeof(MapView), () => new MapView(Context));

    /// <summary>Arrivals, departures and guests on site.</summary>
    public PosTab Stays => new("Séjours", L("Arrivées et départs", "Arrivals and departures"), "sejours", typeof(StaysView), () => new StaysView(Context));

    /// <summary>Hall and sports courts, hour by hour.</summary>
    public PosTab Courts => new("Terrains", L("Salle et terrains", "Hall and courts"), "terrains", typeof(CourtsView), () => new CourtsView(Context));

    /// <summary>The sale: items of the store, cart, payment.</summary>
    public PosTab Store => new(SaleKey, L("Dépanneur", "Store"), "vente", typeof(SaleView), () => new SaleView(Context, Shop, delivers: true));

    /// <summary>The sale at the nightclub: bar, admissions, cart, payment.</summary>
    public PosTab BarSale => new(SaleKey, L("Bar", "Bar"), "bar", typeof(SaleView), () => new SaleView(Context, Bar, delivers: false));

    /// <summary>The door of the nightclub: who comes in, on which admission.</summary>
    public PosTab Door => new("Entrée", L("Entrée", "Door"), "entree", typeof(DoorView), () => new DoorView(Context));

    /// <summary>Orders to bring to the sites today.</summary>
    public PosTab Deliveries => new("Livraisons", L("Livraisons", "Deliveries"), "livraison", typeof(DeliveriesView), () => new DeliveriesView(Context));

    /// <summary>Customers: account, cards, stays, files, history.</summary>
    public PosTab Customers => new(CustomersKey, L("Clients", "Customers"), "clients", typeof(CustomersView), () => new CustomersView(Context));

    public PosTab Invoices => new(InvoicesKey, L("Factures", "Invoices"), "facture", typeof(HistoryView), () => new HistoryView(Context));

    public PosTab Devices => new("Matériel", L("Matériel", "Devices"), "imprimante", typeof(DevicesView), () => new DevicesView(Context));

    internal const string SaleKey = "Vente";
    internal const string CustomersKey = "Clients";
    internal const string InvoicesKey = "Factures";
}

/// <summary>
/// What makes a post its own: its name, its tabs and its colours. Each post of the campground is a small host project
/// (<c>Camping/FrontDesk</c>, <c>Store</c>, <c>Nightclub</c>, <c>Staff</c>) that gives its own to <see cref="CampApp.Run"/>;
/// yours adds its own screens the same way, without changing this project.
/// </summary>
public sealed record PostDesign
{
    /// <summary>The post's name, in the screen's language: window title, sign-in, header.</summary>
    public required Func<Lang, string> Title { get; init; }

    /// <summary>The store's name in the header, the start and the sign-in; without it, the one the server gives (the demo's).</summary>
    public string? StoreName { get; init; }

    /// <summary>
    /// The store's logo (<c>avares://…/logo.png</c>, transparent background) in place of the example's tent: drawn at the
    /// tent's height, as wide as it needs. The height is the palette's: <c>HeaderLogoSize</c> (36) in the header,
    /// <c>GateLogoSize</c> (64) at sign-in. A logo drawn differently in light and dark, or over a coloured header, is an
    /// image resource <c>PostLogo</c> in <see cref="Palette"/> and <see cref="Header"/> instead of a file here.
    /// </summary>
    public Uri? Logo { get; init; }

    /// <summary>The logo already spells the store's name: the header, the startup and the sign-in show the post's name beside it.</summary>
    public bool LogoSaysName { get; init; }

    /// <summary>
    /// The post's tabs, chosen among those of the example (<see cref="CampTabs"/>) and your own. The first one the employee may
    /// open shows at sign-in. Keep a sale tab (<see cref="CampTabs.Store"/>) on a post that takes payment: stays, cards and
    /// invoices are paid there.
    /// </summary>
    public required Func<CampTabs, IReadOnlyList<PosTab>> Tabs { get; init; }

    /// <summary>
    /// A post held in the hand: it opens in a phone-shaped window. Its screens are the same; under 760 px wide, they show one
    /// pane at a time or stack them (<see cref="PosView"/>).
    /// </summary>
    public bool Handheld { get; init; }

    /// <summary>Light or dark until the employee chooses (Devices): the system's by default.</summary>
    public ThemeVariant DefaultTheme { get; init; } = ThemeVariant.Default;

    /// <summary>
    /// Resource dictionary (<c>avares://…/Palette.axaml</c>, keys of Theme/Palette.axaml, light and dark) laid over the
    /// example's; a key it does not name keeps the example's value.
    /// </summary>
    public Uri? Palette { get; init; }

    /// <summary>Same keys as <see cref="Palette"/>, for the header alone: a band in the store's colour, its text and its buttons on it.</summary>
    public Uri? Header { get; init; }
}
