using SimpleCamping.Core;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace SimpleCamping.Forms;

/// <summary>
/// The cart of the sale in progress, shared by every tab: lines, customer, totals, and the buttons that change it. It
/// shows <see cref="Sale.Current"/> exactly as the register returned it: no amount is computed here.
/// After payment it shows the sale just paid (receipt number, change due) until the next item.
/// </summary>
[RequiresPermission("sales.create_cart")]
public sealed class CartPanel : UserControl
{
    private readonly StillDeepPost _post;
    private readonly Label _customer = new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 4, 0, 4) };
    private readonly ListView _lines = Ui.List((Lang.T("Article", "Item"), 210), (Lang.T("Qté", "Qty"), 50), (Lang.T("Total", "Total"), 90));
    private readonly Label _totals = new() { AutoSize = true, Dock = DockStyle.Bottom, Padding = new Padding(0, 6, 0, 6) };
    private readonly Label _lastSale = new() { AutoSize = true, Dock = DockStyle.Bottom };
    private readonly Label _notice = new() { AutoSize = true, Dock = DockStyle.Bottom, MaximumSize = new Size(360, 0) };
    private readonly Button _reprint;
    private readonly Button _age;
    private readonly FlowLayoutPanel _saleButtons;

    public CartPanel(StillDeepPost post)
    {
        _post = post;
        Width = 380;
        _reprint = Ui.Button(Lang.T("Réimprimer le reçu", "Reprint the receipt"), OnReprint);
        _age = Ui.Button(Lang.T("Âge vérifié (pièce vue)", "Age checked (ID seen)"), OnAge);
        _saleButtons = Ui.Row(
            Ui.Button(Lang.T("Client…", "Customer…"), OnCustomer),
            Ui.Button(Lang.T("Terrain…", "Site…"), OnSite),
            Ui.Button(Lang.T("Quantité…", "Quantity…"), OnQuantity),
            Ui.Button(Lang.T("Retirer", "Remove"), OnRemove),
            Ui.Button(Lang.T("Annuler la vente", "Cancel the sale"), OnCancel),
            Ui.Button(Lang.T("Mettre au compte", "Put on account"), OnCharge),
            Ui.Button(Lang.T("Payer", "Pay"), OnPay),
            _age);
        _saleButtons.Dock = DockStyle.Bottom;
        FlowLayoutPanel last = Ui.Row(_reprint);
        last.Dock = DockStyle.Bottom;

        Controls.Add(_lines);
        Controls.Add(_customer);
        Controls.Add(new Label { Text = Lang.T("Panier", "Cart"), AutoSize = true, Dock = DockStyle.Top });
        Controls.Add(_totals);
        Controls.Add(_saleButtons);
        Controls.Add(_lastSale);
        Controls.Add(last);
        Controls.Add(_notice);

        // Questions of an extension open a dialog; the sale asks them, the dialog shows them.
        post.Sale.Ask = question => QuestionDialog.AskAsync(Form.ActiveForm ?? FindForm(), post, question);
        post.Sale.Changed += Render;
        post.Sale.Noticed += ShowNotice;
        post.Sale.Charged += ShowCharged;
        Render();
    }

    /// <summary>Redraws from the last cart the register returned.</summary>
    private void Render()
    {
        Cart? cart = _post.Sale.Current;
        _lines.BeginUpdate();
        _lines.Items.Clear();
        foreach (CartLine line in cart?.Lines ?? [])
        {
            // Amount before taxes, as the subtotal below it; the taxes of the whole sale come under it.
            ListViewItem row = new([line.DisplayName, _post.Format.Quantity(line.Quantity, line.SaleUnit), _post.Format.Money(line.ShownSubtotal)]) { Tag = line };
            _lines.Items.Add(row);
        }
        _lines.EndUpdate();

        _customer.Text = Lang.T("Client : ", "Customer: ") + (cart is { MemberDisplayName.Length: > 0 } ? cart.MemberDisplayName : "—")
            + (cart is { LocationName.Length: > 0 } ? Lang.T(" · Sur place : ", " · On site: ") + cart.LocationName : string.Empty);
        // The engine says when an ID card must be seen (18 and over); it refuses the payment until then.
        _age.Visible = cart is { NeedsAgeCheck: true };
        _totals.Text = cart is null
            ? string.Empty
            : Lang.T("Sous-total : ", "Subtotal: ") + _post.Format.Money(cart.Subtotal) + Environment.NewLine
                + Lang.T("Taxes : ", "Taxes: ") + _post.Format.Money(cart.TaxTotal) + Environment.NewLine
                + Lang.T("Total : ", "Total: ") + _post.Format.Money(cart.GrandTotal);

        Transaction? sold = _post.Sale.LastSale;
        _lastSale.Text = sold is null
            ? string.Empty
            : Lang.T($"Facture {sold.ReceiptNumber} payée. Monnaie à rendre : {_post.Format.Money(sold.ChangeDue)}",
                $"Invoice {sold.ReceiptNumber} paid. Change due: {_post.Format.Money(sold.ChangeDue)}");
        _reprint.Visible = sold is not null;
        if (sold is not null && !ReferenceEquals(sold, _receiptFollowed)) FollowReceipt(sold);
    }

    private Transaction? _receiptFollowed;

    /// <summary>The cart says what the printer accepted for the receipt, never more.</summary>
    private async void FollowReceipt(Transaction sold)
    {
        _receiptFollowed = sold;
        PrintingState state = PrintingState.Unspecified;
        await Ui.RunAsync(_post, null, async () => state = await _post.Sale.ReceiptStateAsync());
        if (!ReferenceEquals(_post.Sale.LastSale, sold)) return;
        _lastSale.Text += Environment.NewLine + state switch
        {
            PrintingState.Sent => Lang.T("Reçu envoyé à l'imprimante.", "Receipt sent to the printer."),
            PrintingState.NoPrinter => Lang.T("Aucune imprimante au poste : le reçu n'est pas imprimé.", "No printer at this register: the receipt is not printed."),
            _ => Lang.T("Impression du reçu non confirmée.", "Receipt printing not confirmed."),
        };
    }

    /// <summary>Last message of the register or of an extension (for example « Site held »).</summary>
    private void ShowNotice(string message) => _notice.Text = message;

    private CartLine? SelectedLine => Ui.Selected<CartLine>(_lines);

    private async void OnCustomer(object? sender, EventArgs e)
    {
        if (Ui.Allowed<CustomerDialog>(_post) && CustomerDialog.Choose(FindForm(), _post) is { } customer)
        {
            await Ui.RunAsync(_post, sender as Control, () => _post.Sale.SetCustomerAsync(customer.MemberId));
        }
    }

    /// <summary>The site the sale goes to; its occupant becomes the customer, or the employee says who pays when the sale has another one.</summary>
    private async void OnSite(object? sender, EventArgs e)
    {
        if (!Ui.Allowed<SiteDialog>(_post) || SiteDialog.Choose(FindForm(), _post) is not { } site) return;
        await Ui.RunAsync(_post, sender as Control, async () =>
        {
            await _post.Sale.SetSiteAsync(site.LocationId);
            if (_post.Sale.Current is not { MemberId.Length: > 0 } sale || sale.LocationProductId != site.LocationId || site.MemberId.Length == 0 || sale.MemberId == site.MemberId) return;
            if (Ui.Confirm(Lang.T($"La vente est au nom de {sale.MemberDisplayName}, mais {site.LocationName} est occupé par {site.MemberDisplayName}. Mettre la vente au nom de {site.MemberDisplayName} ?",
                    $"The sale is in the name of {sale.MemberDisplayName}, but {site.LocationName} is occupied by {site.MemberDisplayName}. Put the sale in the name of {site.MemberDisplayName}?")))
            {
                await _post.Sale.SetCustomerAsync(site.MemberId);
            }
        });
    }

    private async void OnAge(object? sender, EventArgs e) => await Ui.RunAsync(_post, sender as Control, _post.Sale.ConfirmAgeAsync);

    private async void OnCharge(object? sender, EventArgs e)
    {
        if (_post.Sale.Current is { Lines.Count: > 0 }) await Ui.RunAsync(_post, sender as Control, _post.Sale.ChargeToAccountAsync);
    }

    private void ShowCharged(Reservation invoice)
        => ShowNotice(Lang.T($"Facture {invoice.Number} mise au compte : {_post.Format.Money(invoice.BalanceDue)} à payer.",
            $"Invoice {invoice.Number} put on the account: {_post.Format.Money(invoice.BalanceDue)} to pay."));

    /// <summary>The quantity typed is read like the register reads it; the register checks the rest (stock, whole units).</summary>
    private async void OnQuantity(object? sender, EventArgs e)
    {
        if (SelectedLine is not { } line) return;
        string? typed = TextDialog.Ask(FindForm(), Lang.T("Nouvelle quantité", "New quantity"), _post.Format.QuantityInput(ScreenFormat.Units(line.Quantity)));
        if (typed is null) return;
        if (!_post.Format.TryParseNumber(typed, out decimal units) || units <= 0)
        {
            Ui.Error(Lang.T($"« {typed} » n'est pas une quantité valide.", $"\"{typed}\" is not a valid quantity."));
            return;
        }
        await Ui.RunAsync(_post, sender as Control, () => _post.Sale.SetQuantityAsync(line.LineId, units));
    }

    private async void OnRemove(object? sender, EventArgs e)
    {
        if (SelectedLine is { } line) await Ui.RunAsync(_post, sender as Control, () => _post.Sale.RemoveLineAsync(line.LineId));
    }

    private async void OnCancel(object? sender, EventArgs e)
    {
        if (_post.Sale.Current is null || !Ui.Confirm(Lang.T("Annuler la vente ?", "Cancel the sale?"))) return;
        await Ui.RunAsync(_post, sender as Control, _post.Sale.CancelAsync);
    }

    /// <summary>The cart goes to payment, then the payment window takes the payments until the sale is paid.</summary>
    private async void OnPay(object? sender, EventArgs e)
    {
        if (_post.Sale.Current is not { Lines.Count: > 0 } || !Ui.Allowed<PaymentDialog>(_post)) return;
        if (!_post.Sale.InPayment && !await Ui.RunAsync(_post, sender as Control, _post.Sale.BeginPaymentAsync)) return;
        if (!_post.Sale.InPayment) return;
        using PaymentDialog payment = new(_post);
        payment.ShowDialog(FindForm());
    }

    private async void OnReprint(object? sender, EventArgs e) => await Ui.RunAsync(_post, sender as Control, _post.Sale.ReprintReceiptAsync);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _post.Sale.Changed -= Render;
            _post.Sale.Noticed -= ShowNotice;
            _post.Sale.Charged -= ShowCharged;
        }
        base.Dispose(disposing);
    }
}
