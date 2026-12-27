using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>
/// Arrivals and departures: the night stays of the day, in the three groups the engine puts them in
/// (<c>Stay.standing</c>), found by name or by site.
/// </summary>
[RequiresPermission("stay.manage")]
public partial class StaysView : RefreshingView
{
    /// <summary>Every call this screen makes to the POS core (Stays.Core.cs).</summary>
    private readonly StaysCore _core;
    private readonly StayGestures _gestures;
    private IReadOnlyList<Stay> _stays = [];

    public StaysView(PosContext context) : base(context)
    {
        _core = new StaysCore(Screen, Cart, Lang.Culture.Name);
        _gestures = new StayGestures(Context, _core, RunAsync, ReloadAsync);
        InitializeComponent();
        Filter.PlaceholderText = L("Nom ou terrain", "Name or site");
        RefreshButton.Content = L("Actualiser", "Refresh");
    }

    protected override async Task LoadAsync()
    {
        DateTime today = _core.Today;
        // A stay late to leave or never arrived is still live: yesterday's are read too.
        _stays = await _core.ListAsync(today.AddDays(-1), today.AddDays(1));
        Render();
    }

    private void OnFilter(object? sender, TextChangedEventArgs e) => Render();

    private async void OnRefresh(object? sender, RoutedEventArgs e) => await ReloadAsync();

    private void Render()
    {
        string filter = (Filter.Text ?? string.Empty).Trim();
        List<Stay> shown = [.. _stays.Where(s => StayText.IsGuest(s) && s.Live && s.BookingUnit == StayBookingUnit.Night && Matches(s, filter))];
        Fill(Arrivals, L("Arrivées", "Arrivals"), L("Aucune arrivée attendue.", "No arrival expected."),
            shown.Where(s => s.Standing is StayStanding.Arriving or StayStanding.Missed).OrderBy(s => s.StartsAt));
        Fill(Departures, L("Départs", "Departures"), L("Aucun départ aujourd'hui.", "No departure today."),
            shown.Where(s => s.Standing is StayStanding.Departing or StayStanding.Overdue).OrderBy(s => s.EndsAt));
        Fill(Staying, L("Sur place", "On site"), L("Personne d'autre sur place.", "No one else on site."),
            shown.Where(s => s.Standing == StayStanding.Staying).OrderBy(s => s.EndsAt).ThenBy(s => s.LocationCode, StringComparer.Ordinal));
    }

    private bool Matches(Stay stay, string filter)
        => filter.Length == 0 || Has(stay.MemberDisplayName) || Has(stay.LocationCode) || Has(stay.LocationName) || Has(stay.MemberPhone);

    private bool Has(string text) => Lang.Culture.CompareInfo.IndexOf(text, (Filter.Text ?? string.Empty).Trim(),
        System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;

    private void Fill(StackPanel column, string title, string empty, IEnumerable<Stay> stays)
    {
        List<Stay> list = [.. stays];
        column.Children.Clear();
        column.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = title, Classes = { "title" }, FontSize = 20 },
                new Border { Classes = { "pill" }, Child = new TextBlock { Text = Lang.Count(list.Count) }, VerticalAlignment = VerticalAlignment.Center },
            },
        });
        if (list.Count == 0) column.Children.Add(new TextBlock { Text = empty, Classes = { "muted" } });
        foreach (Stay stay in list) column.Children.Add(CardOf(stay));
    }

    private Border CardOf(Stay stay)
    {
        bool late = stay.Standing is StayStanding.Overdue or StayStanding.Missed;
        Border tag = new() { Classes = { "pill" }, Child = new TextBlock { Text = StayText.Standing(stay, Lang) }, VerticalAlignment = VerticalAlignment.Top };
        tag.Classes.Set("danger", late);
        tag.Classes.Set("done", stay.Standing == StayStanding.Staying);
        Grid.SetColumn(tag, 1);
        string people = StayText.People(stay, Lang);
        StackPanel card = new() { Spacing = 6 };
        card.Children.Add(new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 8,
            Children =
            {
                new StackPanel
                {
                    Children =
                    {
                        new TextBlock { Text = StayText.Where(stay), Classes = { "title" }, FontSize = 20 },
                        new TextBlock { Text = stay.MemberDisplayName, Classes = { "strong" } },
                    },
                },
                tag,
            },
        });
        card.Children.Add(new TextBlock { Text = StayText.Window(Screen.Format, stay, Lang), Classes = { "muted" } });
        string contact = string.Join(" · ", new[] { people, stay.MemberPhone }.Where(part => part.Length > 0));
        if (contact.Length > 0) card.Children.Add(new TextBlock { Text = contact, Classes = { "muted" } });
        card.Children.Add(_gestures.Buttons(stay));
        return new Border { Classes = { "card" }, Padding = new Thickness(16), Child = card };
    }
}
