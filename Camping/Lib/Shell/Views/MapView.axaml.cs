using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using StillDeep.Examples.Camping.Common;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>
/// Map of the campground: which site is free, booked or occupied over a period, what it costs, and who is there. A free site
/// is booked from here: it goes into the sale, where it is paid.
/// </summary>
[SignedInPage]
public partial class MapView : RefreshingView
{
    private const string Sell = "sales.create_cart";

    /// <summary>Days after the period whose stays are listed under a site.</summary>
    private const int DaysAhead = 31;

    /// <summary>Every call this screen makes to the POS core (Stays.Core.cs).</summary>
    private readonly StaysCore _core;
    private readonly StayGestures _gestures;

    private SitePlan? _plan;

    /// <summary>State of every site over the period; null while it is read.</summary>
    private IReadOnlyDictionary<string, StayLocationStateEntry>? _states;
    private IReadOnlyList<Stay> _stays = [];
    private DateTime _today;
    private DateTime _arrival;
    private DateTime _departure;

    /// <summary>The period follows the day of the campground until the employee chooses one.</summary>
    private bool _tonight = true;
    private StayLocation? _zone;
    private StayLocation? _site;
    private int _people = 2;

    /// <summary>Price of the period on the site shown, for its people; null while it is read.</summary>
    private StayQuote? _quote;
    private int _quoted;

    public MapView(PosContext context) : base(context)
    {
        _core = new StaysCore(Screen, Cart, Lang.Culture.Name);
        _gestures = new StayGestures(Context, _core, RunAsync, ReloadAsync);
        InitializeComponent();
        ArrivalLabel.Text = L("Arrivée", "Arrival");
        DepartureLabel.Text = L("Départ", "Departure");
        TonightButton.Content = L("Ce soir", "Tonight");
        Reading.Text = L("Lecture du plan…", "Reading the map…");
        CampCrumb.Content = "Camping";
        foreach (StayLocationState state in (StayLocationState[])[StayLocationState.Free, StayLocationState.Booked, StayLocationState.InHouse, StayLocationState.Blocked])
        {
            Legend.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                Children = { new Border { Classes = { "lot", "key", StayText.Style(state) } }, new TextBlock { Text = StayText.State(state, Lang), Classes = { "muted" } } },
            });
        }
        Map.ZoneChosen += async zone => await OpenAsync(zone);
        Map.SiteChosen += async site => await ChooseAsync(site);
        Arrival.SelectedDateChanged += async (_, _) => await PeriodChangedAsync(arrivalMoved: true);
        Departure.SelectedDateChanged += async (_, _) => await PeriodChangedAsync(arrivalMoved: false);
    }

    /// <summary>Plan, day of the campground, state of every site over the period and stays to come.</summary>
    protected override async Task LoadAsync()
    {
        _today = _core.Today;
        if (_tonight) SetPeriod(_today, _today.AddDays(1));
        DateTime arrival = _arrival, departure = _departure;
        SitePlan plan = await _core.PlanAsync();
        IReadOnlyDictionary<string, StayLocationStateEntry> states = await _core.StatesAsync(arrival, departure);
        IReadOnlyList<Stay> stays = await _core.ListAsync((arrival < _today ? arrival : _today).AddDays(-1), departure.AddDays(DaysAhead));
        if (arrival != _arrival || departure != _departure) return;
        _plan = plan;
        _states = states;
        _stays = stays;
        ShowDates();
        Draw();
        await QuoteAsync();
    }

    /// <summary>
    /// Another period: the states and the price on screen were those of the one before. They leave at once, so nothing is booked at
    /// the price of other dates, even when the next reading fails.
    /// </summary>
    private void SetPeriod(DateTime arrival, DateTime departure)
    {
        if (arrival == _arrival && departure == _departure) return;
        (_arrival, _departure) = (arrival, departure);
        _states = null;
        _quote = null;
        _quoted++;
        Draw();
    }

    /// <summary>The calendars follow the period without starting a new reading.</summary>
    private void ShowDates()
    {
        Arrival.SelectedDate = _arrival;
        Departure.SelectedDate = _departure;
    }

    private async Task PeriodChangedAsync(bool arrivalMoved)
    {
        if (Arrival.SelectedDate is not { } arrival || Departure.SelectedDate is not { } departure) return;
        // The calendars also tell of the period the screen writes, after it has: only other dates are a choice.
        if (arrival.Date == _arrival && departure.Date == _departure) return;
        _tonight = false;
        // One night at least: the other date follows the one that moved.
        if (departure.Date > arrival.Date) SetPeriod(arrival.Date, departure.Date);
        else if (arrivalMoved) SetPeriod(arrival.Date, arrival.Date.AddDays(1));
        else SetPeriod(departure.Date.AddDays(-1), departure.Date);
        ShowDates();
        await ReloadAsync();
    }

    private async void OnTonight(object? sender, RoutedEventArgs e)
    {
        _tonight = true;
        await ReloadAsync();
    }

    private void OnCamp(object? sender, RoutedEventArgs e)
    {
        _zone = null;
        _site = null;
        Draw();
    }

    private void OnZoneCrumb(object? sender, RoutedEventArgs e)
    {
        _site = null;
        Draw();
    }

    private Task OpenAsync(StayLocation zone)
    {
        _zone = zone;
        _site = null;
        Draw();
        return Task.CompletedTask;
    }

    private async Task ChooseAsync(StayLocation site)
    {
        _site = site;
        if (site.HasCapacity && _people > site.Capacity) _people = site.Capacity;
        _quote = null;
        Draw();
        await RunAsync(QuoteAsync);
    }

    /// <summary>Price of the period on the site shown, from the engine; a late answer never replaces a more recent one.</summary>
    private async Task QuoteAsync()
    {
        int turn = ++_quoted;
        if (_site is not { BookingUnit: StayBookingUnit.Night } site || !Bookable(site)) return;
        StayQuote quote = await _core.QuoteAsync(site.LocationId, StaysCore.Nights(_arrival, _departure), _people);
        if (turn != _quoted) return;
        _quote = quote;
        ShowSide();
    }

    private StayLocationState StateOf(StayLocation location)
        => Read(location)?.State ?? StayLocationState.Unspecified;

    private StayLocationStateEntry? Read(StayLocation location) => _states?.GetValueOrDefault(location.LocationId);

    /// <summary>The engine would take a stay there for the period: free, in no cart, not over.</summary>
    private bool Bookable(StayLocation location) => Read(location)?.Bookable == true;

    private void Draw()
    {
        CampCrumb.IsChecked = _zone is null;
        ZoneCrumb.IsVisible = _zone is not null;
        ZoneCrumb.IsChecked = _zone is not null;
        ZoneCrumb.Content = _zone?.Name;
        Reading.IsVisible = _plan is null;
        if (_plan is not { } plan) return;
        CampCrumb.Content = plan.Root?.Name ?? "Camping";
        Map.Show(plan, _zone, StateOf, Caption, _site?.LocationId, Lang);
        ShowSide();
    }

    /// <summary>« 4 libres sur 12 » beside the name of a zone.</summary>
    private string Caption(StayLocation zone)
    {
        List<StayLocation> places = [.. _plan!.Children(zone.LocationId).Where(l => l.BookingUnit != StayBookingUnit.Unspecified)];
        if (places.Count == 0) return string.Empty;
        if (places.All(p => p.BookingUnit == StayBookingUnit.Hour)) return L("à l'heure", "by the hour");
        if (_states is null) return string.Empty;
        int free = places.Count(Bookable);
        return L($"{free} {(free > 1 ? "libres" : "libre")} sur {places.Count}", $"{free} free of {places.Count}");
    }

    private void ShowSide()
    {
        Side.Children.Clear();
        if (_site is { } site) ShowSite(site);
        else ShowOverview();
    }

    /// <summary>Without a site: the zone, or today's arrivals and departures.</summary>
    private void ShowOverview()
    {
        Side.Children.Add(Title(_zone?.Name ?? L("Aujourd'hui", "Today")));
        if (_zone is { } zone)
        {
            Side.Children.Add(Muted(zone.Description.Length > 0 ? zone.Description : SitePlan.Summary(zone, Lang.Culture)));
            Side.Children.Add(Muted(L("Touchez un emplacement pour voir son prix et ses séjours.", "Touch a site to see its price and its stays.")));
            return;
        }
        // Nights only, like the arrivals and departures screen: the hall and the courts have their own.
        List<Stay> guests = [.. _stays.Where(s => StayText.IsGuest(s) && s.BookingUnit == StayBookingUnit.Night)];
        Add(guests.Count(s => s.Standing == StayStanding.Arriving), "arrivée attendue", "arrivées attendues", "expected arrival", "expected arrivals");
        Add(guests.Count(s => s.Standing is StayStanding.Departing or StayStanding.Overdue), "départ", "départs", "departure", "departures");
        Add(guests.Count(s => s.InHouse), "séjour sur place", "séjours sur place", "stay on site", "stays on site");
        Side.Children.Add(Muted(L("Touchez une zone du plan pour voir ses emplacements.", "Touch an area of the map to see its sites.")));

        void Add(int count, string one, string many, string oneEnglish, string manyEnglish)
            => Side.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                Children =
                {
                    new TextBlock { Text = Lang.Count(count), Classes = { "title" }, FontSize = 28, MinWidth = 40 },
                    new TextBlock { Text = Lang.IsEnglish ? count == 1 ? oneEnglish : manyEnglish : count > 1 ? many : one, VerticalAlignment = VerticalAlignment.Center },
                },
            });
    }

    private void ShowSite(StayLocation site)
    {
        Side.Children.Add(Title(site.DisplayName));
        if (SitePlan.Summary(site, Lang.Culture) is { Length: > 0 } facts) Side.Children.Add(Muted(facts));
        if (site.BookingUnit == StayBookingUnit.Hour)
        {
            Side.Children.Add(new TextBlock { Text = SiteRates.Hourly(site, Lang.Culture), Classes = { "strong" } });
            Side.Children.Add(Muted(L("Se réserve à l'heure, dans l'onglet Salle et terrains.", "Booked by the hour, in the Hall and courts tab.")));
        }
        else
        {
            if (SiteRates.Rate(site, Lang.Culture) is { } rate) Side.Children.Add(new TextBlock { Text = rate, Classes = { "strong" } });
            ShowPeriod(site);
        }

        Side.Children.Add(new TextBlock { Text = L("Séjours", "Stays"), Classes = { "group" }, Margin = new Avalonia.Thickness(0, 8, 0, 0) });
        List<Stay> stays = [.. _stays.Where(s => s.LocationId == site.LocationId && s.Live).OrderBy(s => s.StartsAt)];
        if (stays.Count == 0) Side.Children.Add(Muted(L("Aucun séjour à venir.", "No upcoming stay.")));
        foreach (Stay stay in stays)
        {
            string people = StayText.People(stay, Lang);
            StackPanel card = new() { Spacing = 4, Margin = new Avalonia.Thickness(0, 0, 0, 8) };
            card.Children.Add(new TextBlock { Text = people.Length > 0 ? $"{StayText.Who(stay, Lang)}, {people}" : StayText.Who(stay, Lang), Classes = { "strong" } });
            card.Children.Add(Muted($"{StayText.Standing(stay, Lang)} · {StayText.Window(Screen.Format, stay, Lang)}"));
            if (stay.InvoiceNumber.Length > 0)
            {
                card.Children.Add(Muted(L("Facture ", "Invoice ") + stay.InvoiceNumber + (stay.TransactionOpen ? L(", solde à payer", ", balance due") : string.Empty)));
            }
            card.Children.Add(_gestures.Buttons(stay));
            Side.Children.Add(card);
        }
    }

    /// <summary>State of the site over the period; free, its price for these people and the booking.</summary>
    private void ShowPeriod(StayLocation site)
    {
        string state = Read(site)?.Held == true ? L("Dans un panier", "In a cart") : StayText.State(StateOf(site), Lang);
        Side.Children.Add(new TextBlock
        {
            Text = L($"{state} du {Lang.ShortDay(_arrival)} au {Lang.ShortDay(_departure)}", $"{state} from {Lang.ShortDay(_arrival)} to {Lang.ShortDay(_departure)}"),
            Classes = { "group" },
            Margin = new Avalonia.Thickness(0, 8, 0, 0),
        });
        if (!Bookable(site)) return;
        if (_quote is not { } quote)
        {
            Side.Children.Add(Muted(L("Calcul du prix…", "Computing the price…")));
            return;
        }
        if (!quote.Priceable)
        {
            Side.Children.Add(Muted(SiteRates.Refusal(site, quote, Lang.Culture) ?? Screen.Refusals.Of(quote.RefusalCode)
                ?? L("Ces dates ne se vendent pas.", "These dates cannot be sold.")));
            return;
        }
        if (SiteRates.Detail(quote) is { } detail) Side.Children.Add(Muted(detail));
        if (!Screen.Can(Sell)) return;
        ComboBox people = new() { ItemsSource = Enumerable.Range(1, site.HasCapacity ? site.Capacity : 8).ToList(), SelectedItem = _people, MinWidth = 72 };
        people.SelectionChanged += async (_, _) =>
        {
            if (people.SelectedItem is not int count || count == _people) return;
            _people = count;
            _quote = null;
            ShowSide();
            await RunAsync(QuoteAsync);
        };
        Side.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { people, new TextBlock { Text = L("personnes", "people"), VerticalAlignment = VerticalAlignment.Center } } });
        Button book = new()
        {
            Classes = { "primary", "block" },
            Content = L($"Réserver : {Screen.Format.Money(quote.Total)} avant taxes", $"Book: {Screen.Format.Money(quote.Total)} before taxes"),
        };
        StayWindow nights = StaysCore.Nights(_arrival, _departure);
        int party = _people;
        book.Click += async (_, _) =>
        {
            book.IsEnabled = false;
            await RunAsync(() => BookAsync(site, nights, party));
            book.IsEnabled = true;
        };
        Side.Children.Add(book);
    }

    /// <summary>The nights of the price shown go into the sale, in the name of its customer (chosen now when it has none).</summary>
    private async Task BookAsync(StayLocation site, StayWindow nights, int people)
    {
        if (!await EnsureCustomerAsync(_core.SetCustomerAsync)) return;
        if (await _core.BookAsync(site.LocationId, nights, people) is null) return;
        if (Shell is { } shell) await shell.ShowSaleAsync();
    }

    private static TextBlock Title(string text) => new() { Text = text, Classes = { "title" }, FontSize = 22, TextWrapping = TextWrapping.Wrap };

    private static TextBlock Muted(string text) => new() { Text = text, Classes = { "muted" }, TextWrapping = TextWrapping.Wrap };
}
