using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using StillDeep.Examples.Camping.Shell.Dialogs;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;
using RpcException = Grpc.Core.RpcException;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>
/// Door of the nightclub: a visitor pays the night admission; a guest of the campground has theirs and may put the night on
/// their account. The engine decides who is a guest right now and refuses the camper admission to anyone else.
/// </summary>
[RequiresPermission("sales.create_cart")]
public partial class DoorView : RefreshingView
{
    /// <summary>Every call this screen makes to the POS core (DoorView.Core.cs).</summary>
    private readonly DoorCore _core;

    /// <summary>Stay of the sale's customer, and whose it is.</summary>
    private Stay? _stay;
    private string _stayOf = string.Empty;

    /// <summary>The server said whether that customer stays here; false while it is read, or when it did not answer.</summary>
    private bool _stayRead;

    public DoorView(PosContext context) : base(context)
    {
        _core = new DoorCore(Screen, Cart);
        InitializeComponent();
        SaleTitle.Text = L("Cette entrée", "This entry");
        Empty.Text = L("Touchez une entrée pour commencer.", "Touch an admission to start.");
        TaxLabel.Text = "Taxes";
        TotalLabel.Text = "Total";
        PayButton.Content = L("Encaisser", "Take payment");
        ChargeButton.Content = L("Mettre au compte", "Put on account");
        Cart.Changed += OnCartChanged;
        Render();
    }

    /// <summary>Prices of the admissions, read again with the screen: they may change with the hour.</summary>
    protected override async Task LoadAsync()
    {
        IReadOnlyList<Product> items = await _core.ItemsAsync();
        Tickets.Children.Clear();
        foreach (Product item in items) Tickets.Children.Add(TicketOf(item));
        await ReadStayAsync();
    }

    private Button TicketOf(Product item)
    {
        Button ticket = new()
        {
            Classes = { "ticket" },
            Content = new StackPanel
            {
                Spacing = 4,
                Children =
                {
                    new TextBlock { Text = item.DisplayName, Classes = { "title" }, FontSize = 19, TextWrapping = TextWrapping.Wrap },
                    new TextBlock { Text = Screen.Format.TilePrice(item.TilePrice) + (item.RequiresAgeVerification ? L(" · 18 ans et plus", " · 18 and over") : string.Empty), FontSize = 16 },
                },
            },
        };
        ticket.Click += async (_, _) => await RunAsync(() => AddAsync(item));
        return ticket;
    }

    /// <summary>One more admission; an ID card is seen once per sale (<c>Cart.needs_age_check</c>).</summary>
    private async Task AddAsync(Product item)
    {
        Cart.StartNew();
        if (await _core.Sale.AddAsync(new AddItemRequest { ProductId = item.ProductId }) is null) return;
        if (Cart.Current is not { NeedsAgeCheck: true } || Shell is not { } shell) return;
        if (await shell.ConfirmAsync(L("Vérifier l'âge", "Check the age"), L("Avez-vous vu une pièce d'identité ?", "Have you seen an ID card?"),
                L("Âge vérifié", "Age checked"), L("Pas maintenant", "Not now")))
        {
            await _core.Sale.ConfirmAgeAsync();
        }
    }

    private void OnCartChanged() => Dispatcher.UIThread.Post(async () =>
    {
        Render();
        await RunAsync(ReadStayAsync);
    });

    /// <summary>Is the customer of the sale staying at the campground tonight? Read when the customer changes.</summary>
    private async Task ReadStayAsync()
    {
        string member = Cart.Current?.MemberId ?? string.Empty;
        if (member == _stayOf) return;
        _stayOf = member;
        _stay = null;
        _stayRead = false;
        Render();
        if (member.Length == 0) return;
        try
        {
            Stay? stay = await _core.CurrentStayAsync(member);
            if (member != _stayOf) return;
            _stay = stay;
            _stayRead = true;
        }
        catch (RpcException)
        {
            // Not read: asked again with the next reading of the screen.
            if (member == _stayOf) _stayOf = string.Empty;
            throw;
        }
        Render();
    }

    private void Render()
    {
        Cart? cart = Cart.Current;
        bool customer = cart is { MemberId.Length: > 0 };
        GuestName.Text = customer ? cart!.MemberDisplayName : L("Visiteur", "Visitor");
        GuestStay.Text = !customer ? L("Entrée de la soirée, payée sur place.", "Night admission, paid on the spot.")
            : _stay is { } stay ? L($"Campeur sur {StayText.Where(stay)} : entrée campeur, la soirée peut aller au compte.", $"Camper on {StayText.Where(stay)}: camper admission, the night can go on the account.")
            : _stayRead ? L("Ne loge pas au camping en ce moment.", "Not staying at the campground right now.")
            : L("Séjour pas encore vérifié.", "Stay not checked yet.");
        PickButton.Content = customer ? L("Autre client", "Other customer") : L("C'est un campeur", "They are a camper");
        PickButton.IsVisible = Screen.Can("member.search");

        List<CartLine> lines = [.. cart?.Lines.Where(l => l.ParentLineId.Length == 0) ?? []];
        Lines.Children.Clear();
        foreach (CartLine line in lines) Lines.Children.Add(LineOf(line));
        bool any = lines.Count > 0;
        Empty.IsVisible = !any;
        TaxRow.IsVisible = TotalRow.IsVisible = PayButton.IsVisible = any;
        ChargeButton.IsVisible = any && customer;
        Tax.Text = Screen.Format.Money(cart?.TaxTotal);
        Total.Text = Screen.Format.Money(cart?.GrandTotal);
    }

    private Grid LineOf(CartLine line)
    {
        TextBlock total = new() { Text = Screen.Format.Money(line.ShownSubtotal), Classes = { "strong" }, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(total, 1);
        Button remove = new() { Classes = { "ghost" }, Content = "×", MinHeight = 28, Padding = new Avalonia.Thickness(10, 0) };
        ToolTip.SetTip(remove, L("Retirer", "Remove"));
        remove.Click += async (_, _) => await RunAsync(() => _core.Sale.RemoveLineAsync(line.LineId));
        Grid.SetColumn(remove, 2);
        decimal quantity = ScreenFormat.Units(line.Quantity);
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"),
            Children =
            {
                new TextBlock { Text = quantity == 1 ? line.DisplayName : $"{Lang.QuantityInput(quantity)} x {line.DisplayName}", VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap },
                total,
                remove,
            },
        };
    }

    private async void OnPick(object? sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (await CustomerPickerDialog.ShowAsync(Context) is not { } customer) return;
        await _core.Sale.SetCustomerAsync(ContractIds.Text(customer.Id));
    });

    /// <summary>Payment is the one of the sale tab: cash, card, Camping Card, receipt.</summary>
    private async void OnPay(object? sender, RoutedEventArgs e)
    {
        if (Shell is { } shell && await shell.ShowSaleAsync() is { } sale) await sale.PayAsync();
    }

    private async void OnCharge(object? sender, RoutedEventArgs e)
    {
        if (Shell is { } shell && await shell.ShowSaleAsync() is { } sale) await sale.ChargeAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Cart.Changed -= OnCartChanged;
        base.Dispose(disposing);
    }
}
