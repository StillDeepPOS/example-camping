using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using StillDeep.Examples.Camping.Common;
using StillDeep.Shared.Access;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>Today's orders to bring to the sites: where, for whom, what, and whether it is already paid.</summary>
[RequiresPermission("receipt.find")]
public partial class DeliveriesView : RefreshingView
{
    /// <summary>Every call this screen makes to the POS core (DeliveriesView.Core.cs).</summary>
    private readonly DeliveriesCore _core;

    public DeliveriesView(PosContext context) : base(context)
    {
        _core = new DeliveriesCore(Screen);
        InitializeComponent();
        Heading.Text = L("Livraisons du jour", "Today's deliveries");
        Help.Text = L("Commandes du site web, de l'application des employés et du dépanneur, la plus récente d'abord.", "Orders from the website, the staff app and the store, latest first.");
        RefreshButton.Content = L("Actualiser", "Refresh");
        None.Text = L("Lecture des livraisons…", "Reading the deliveries…");
    }

    protected override async Task LoadAsync()
    {
        IReadOnlyList<CampDelivery> deliveries = await _core.TodayAsync();
        None.IsVisible = deliveries.Count == 0;
        None.Text = L("Aucune livraison aujourd'hui.", "No delivery today.");
        Orders.Children.Clear();
        foreach (CampDelivery delivery in deliveries) Orders.Children.Add(CardOf(delivery));
    }

    private async void OnRefresh(object? sender, RoutedEventArgs e) => await ReloadAsync();

    private Border CardOf(CampDelivery delivery)
    {
        Border paid = new()
        {
            Classes = { "pill", delivery.Paid ? "done" : "copper" },
            VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = delivery.Paid ? L("Payée", "Paid") : L("Au compte", "On account") },
        };
        Grid.SetColumn(paid, 1);
        StackPanel card = new() { Spacing = 4 };
        card.Children.Add(new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children = { new TextBlock { Text = delivery.Location, Classes = { "title" }, FontSize = 20, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, paid },
        });
        card.Children.Add(new TextBlock { Text = delivery.Customer, Classes = { "strong" } });
        foreach (string item in delivery.Items) card.Children.Add(new TextBlock { Text = "• " + item, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        card.Children.Add(new TextBlock
        {
            Text = $"{Screen.Format.TimeLabel(delivery.At)} · {delivery.InvoiceNumber} · {Lang.Cents(delivery.TotalCents)}",
            Classes = { "muted" },
            Margin = new Thickness(0, 6, 0, 0),
        });
        return new Border { Classes = { "card" }, Padding = new Thickness(16), Child = card };
    }
}
