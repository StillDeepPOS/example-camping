using SimpleCamping.Core;
using SimpleCamping.Forms;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace SimpleCamping.Nightclub;

/// <summary>
/// The door: one button per admission. For a camper, choose them in the cart first (Customer…): the engine refuses the
/// camper admission to anyone who is not staying at the campground right now.
/// </summary>
[RequiresPermission("sales.create_cart")]
internal sealed class DoorView : UserControl
{
    private readonly StillDeepPost _post;
    private readonly FlowLayoutPanel _admissions = new() { Dock = DockStyle.Fill, Padding = new Padding(12) };
    private readonly Label _guest = new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(12) };
    private string _guestId = string.Empty;

    public DoorView(StillDeepPost post)
    {
        _post = post;
        Controls.Add(_admissions);
        Controls.Add(_guest);
        post.Sale.Changed += ShowGuest;
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await Ui.RunAsync(_post, null, async () =>
        {
            foreach (Product item in await _post.Nightclub.DoorItemsAsync())
            {
                Button sell = Ui.Button($"{item.DisplayName}{Environment.NewLine}{_post.Catalog.PriceText(item)}",
                    async (s, _) => await Ui.RunAsync(_post, s as Control, () => _post.Sale.AddProductAsync(item.ProductId)));
                sell.MinimumSize = new Size(220, 80);
                _admissions.Controls.Add(sell);
            }
        });
        ShowGuest();
    }

    /// <summary>Where the customer of the sale stays tonight, read when that customer changes.</summary>
    private async void ShowGuest()
    {
        string customer = _post.Sale.Current?.MemberId ?? string.Empty;
        if (customer.Length > 0 && customer == _guestId) return;
        _guestId = customer;
        _guest.Text = customer.Length == 0 ? Lang.T("Visiteur", "Visitor") : Lang.T("Séjour pas encore vérifié.", "Stay not checked yet.");
        if (customer.Length == 0) return;
        bool read = await Ui.RunAsync(_post, null, async () =>
        {
            Stay? stay = await _post.Nightclub.CurrentStayAsync(customer);
            if (customer != _guestId) return; // another customer was chosen meanwhile
            _guest.Text = stay is null
                ? Lang.T("Ne loge pas au camping en ce moment.", "Not staying at the campground right now.")
                : Lang.T($"Campeur : {stay.LocationName}", $"Camper: {stay.LocationName}");
        });
        if (!read && customer == _guestId) _guestId = string.Empty; // the server did not answer: asked again at the next change of the sale
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _post.Sale.Changed -= ShowGuest;
        base.Dispose(disposing);
    }
}
