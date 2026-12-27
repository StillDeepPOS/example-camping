using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using StillDeep.Examples.Camping.Common;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>
/// Hall and sports courts, hour by hour: what is free, booked, closed or already over is what the engine says; so are the
/// price and the refusal of a longer rental.
/// </summary>
[RequiresPermission("sales.create_cart")]
public partial class CourtsView : RefreshingView
{
    /// <summary>Hours shown: the engine closes those outside the schedule of a place.</summary>
    private const int FirstHour = 8;
    private const int LastHour = 23;

    /// <summary>Longest rental offered in one gesture.</summary>
    private const int LongestRental = 4;

    /// <summary>Every call this screen makes to the POS core (Stays.Core.cs).</summary>
    private readonly StaysCore _core;

    private SitePlan? _plan;
    private IReadOnlyList<StayStateSlot> _slots = [];
    private DateTime _today;
    private DateTime _day;

    /// <summary>Place and hour touched, and the length asked.</summary>
    private (StayLocation Place, StayStateSlot Slot)? _chosen;
    private int _length = 1;
    private int _quoted;

    public CourtsView(PosContext context) : base(context)
    {
        _core = new StaysCore(Screen, Cart, Lang.Culture.Name);
        InitializeComponent();
        TodayButton.Content = L("Aujourd'hui", "Today");
        ToolTip.SetTip(PreviousButton, L("Jour précédent", "Previous day"));
        ToolTip.SetTip(NextButton, L("Jour suivant", "Next day"));
        BookButton.Content = L("Mettre au panier", "Add to cart");
        Day.SelectedDateChanged += async (_, _) =>
        {
            // The calendar also tells of the day the screen writes, after it has: only another day is a choice.
            if (Day.SelectedDate is { } day && day.Date != _day) await ShowDayAsync(day.Date);
        };
        for (int hours = 1; hours <= LongestRental; hours++)
        {
            int length = hours;
            ToggleButton button = new() { Classes = { "segment" }, Content = $"{hours} h", IsChecked = hours == _length };
            button.Click += async (_, _) => await LengthAsync(length);
            Lengths.Children.Add(button);
        }
    }

    protected override async Task LoadAsync()
    {
        _today = _core.Today;
        if (_day == default) _day = _today;
        DateTime day = _day;
        SitePlan plan = await _core.PlanAsync();
        IReadOnlyList<StayStateSlot> slots = await _core.HoursAsync(day, FirstHour, LastHour - FirstHour);
        if (day != _day) return;
        _plan = plan;
        _slots = slots;
        Render();
    }

    private async Task ShowDayAsync(DateTime day)
    {
        _day = day;
        _chosen = null;
        ShowChoice();
        await ReloadAsync();
    }

    private async void OnPrevious(object? sender, RoutedEventArgs e) => await ShowDayAsync(_day.AddDays(-1));

    private async void OnNext(object? sender, RoutedEventArgs e) => await ShowDayAsync(_day.AddDays(1));

    private async void OnToday(object? sender, RoutedEventArgs e) => await ShowDayAsync(_today);

    private void Render()
    {
        if (_plan is not { } plan) return;
        Day.SelectedDate = _day;
        DayText.Text = Lang.LongDay(_day);
        Hours.Children.Clear();
        Hours.ColumnDefinitions = new ColumnDefinitions("230," + string.Join(',', Enumerable.Repeat("*", _slots.Count)));
        List<StayLocation> places = [.. plan.Facilities.OrderBy(p => p.RequiresStay).ThenBy(p => p.Name, Lang.Names)];
        Hours.RowDefinitions = new RowDefinitions(string.Join(',', Enumerable.Repeat("Auto", places.Count)));
        int chosen = _chosen is { } touched ? _slots.ToList().FindIndex(s => Equals(s.Window, touched.Slot.Window)) : -1;
        for (int row = 0; row < places.Count; row++)
        {
            StayLocation place = places[row];
            StackPanel name = new()
            {
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new TextBlock { Text = place.Name, Classes = { "strong" } },
                    new TextBlock { Text = SiteRates.Hourly(place, Lang.Culture), Classes = { "muted" }, FontSize = 12 },
                },
            };
            Grid.SetRow(name, row);
            Hours.Children.Add(name);
            for (int column = 0; column < _slots.Count; column++)
            {
                Button hour = HourOf(place, _slots[column], FirstHour + column);
                hour.Classes.Set("chosen", place.LocationId == _chosen?.Place.LocationId && column >= chosen && column < chosen + _length);
                Grid.SetRow(hour, row);
                Grid.SetColumn(hour, column + 1);
                Hours.Children.Add(hour);
            }
        }
    }

    private Button HourOf(StayLocation place, StayStateSlot slot, int hour)
    {
        StayLocationStateEntry entry = slot.Items.FirstOrDefault(i => i.LocationId == place.LocationId) ?? new StayLocationStateEntry { State = StayLocationState.Blocked };
        Button box = new() { Classes = { "hour", StayText.Style(entry.State) }, Content = L($"{hour} h", $"{hour}:00"), IsEnabled = entry.Bookable };
        box.Classes.Set("held", entry.Held);
        box.Classes.Set("past", slot.Past);
        string state = slot.Past ? L("Passé", "Past") : entry.Held ? L("Dans un panier", "In a cart") : StayText.State(entry.State, Lang);
        ToolTip.SetTip(box, entry.Holder is { } holder ? $"{state} : {StayText.Who(holder, Lang)}" : state);
        ToolTip.SetShowOnDisabled(box, true);
        box.Click += async (_, _) =>
        {
            _chosen = (place, slot);
            await LengthAsync(_length);
        };
        return box;
    }

    private async Task LengthAsync(int hours)
    {
        _length = hours;
        Render();
        ShowChoice();
        await RunAsync(QuoteAsync);
    }

    private void ShowChoice()
    {
        Choice.IsVisible = _chosen is not null;
        for (int i = 0; i < Lengths.Children.Count; i++) ((ToggleButton)Lengths.Children[i]).IsChecked = i + 1 == _length;
        ChoiceText.Text = _chosen?.Place.Name;
        PriceText.Text = L("Calcul du prix…", "Computing the price…");
        BookButton.IsEnabled = false;
    }

    /// <summary>Price and wording of the window from the engine, or why it does not sell.</summary>
    private async Task QuoteAsync()
    {
        int turn = ++_quoted;
        if (_chosen is not { } chosen) return;
        StayQuote quote = await _core.QuoteAsync(chosen.Place.LocationId, Window(chosen.Slot));
        if (turn != _quoted) return;
        PriceText.Text = quote.Priceable
            ? $"{quote.WindowLabel} · " + (quote.Total is { Cents: > 0 } ? Screen.Format.Money(quote.Total) + L(" avant taxes", " before taxes") : L("gratuit", "free"))
            : SiteRates.Refusal(chosen.Place, quote, Lang.Culture) ?? Screen.Refusals.Of(quote.RefusalCode) ?? L("Ces heures ne se vendent pas.", "These hours cannot be sold.");
        BookButton.IsEnabled = quote.Priceable;
    }

    private StayWindow Window(StayStateSlot slot) => new() { StartsAt = slot.Window.StartsAt, Hours = _length };

    /// <summary>The hours go into the sale, in the name of its customer (chosen now when it has none); the screen stays for another.</summary>
    private async void OnBook(object? sender, RoutedEventArgs e)
    {
        if (_chosen is not { } chosen) return;
        BookButton.IsEnabled = false;
        await RunAsync(async () =>
        {
            if (!await EnsureCustomerAsync(_core.SetCustomerAsync)) return;
            if (await _core.BookAsync(chosen.Place.LocationId, Window(chosen.Slot)) is null) return;
            Shell?.NotifySuccess(L($"{chosen.Place.Name} au panier.", $"{chosen.Place.Name} in the cart."));
            _chosen = null;
            ShowChoice();
            await ReloadAsync();
        });
        BookButton.IsEnabled = _chosen is not null;
    }
}
