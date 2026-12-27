using SimpleCamping.Core;
using SimpleCamping.Forms;
using StillDeep.Shared.Access;

namespace SimpleCamping.Staff;

/// <summary>What to bring, and to which site: today's orders with a delivery.</summary>
[RequiresPermission("receipt.find")]
internal sealed class DeliveriesView : UserControl
{
    private readonly StillDeepPost _post;
    private readonly ListView _deliveries = Ui.List((Lang.T("Heure", "Time"), 70), (Lang.T("Terrain", "Site"), 130), (Lang.T("Client", "Guest"), 160),
        (Lang.T("Articles", "Items"), 380));

    public DeliveriesView(StillDeepPost post)
    {
        _post = post;
        Controls.Add(_deliveries);
        Controls.Add(Ui.Row(Ui.Button(Lang.T("Actualiser", "Refresh"), async (_, _) => await LoadAsync())));
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await LoadAsync();
    }

    private async Task LoadAsync()
        => await Ui.RunAsync(_post, null, async () =>
        {
            IReadOnlyList<Delivery> today = await _post.Deliveries.TodayAsync();
            _deliveries.Items.Clear();
            foreach (Delivery order in today)
            {
                _deliveries.Items.Add(new ListViewItem([_post.Format.TimeLabel(order.Sale.OpenedAt ?? order.Sale.FinalizedAt), order.Sale.LocationName,
                    order.Sale.MemberDisplayName, string.Join(", ", order.Items)]));
            }
        });
}
