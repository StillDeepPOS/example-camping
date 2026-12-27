using SimpleCamping.Core;
using SimpleCamping.Forms;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace SimpleCamping.Staff;

/// <summary>Who is on each site right now, for the round.</summary>
[SignedInPage]
internal sealed class OccupiedView : UserControl
{
    private readonly StillDeepPost _post;
    private readonly ListView _sites = Ui.List((Lang.T("Terrain", "Site"), 220), (Lang.T("Client", "Guest"), 220), (Lang.T("Départ", "Departure"), 180));

    public OccupiedView(StillDeepPost post)
    {
        _post = post;
        Controls.Add(_sites);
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
            IReadOnlyList<StayOccupiedLocation> occupied = await _post.Stays.OccupiedAsync();
            _sites.Items.Clear();
            foreach (StayOccupiedLocation site in occupied)
            {
                _sites.Items.Add(new ListViewItem([site.LocationName, site.MemberDisplayName, site.EndsAt is null ? string.Empty : _post.Format.DateTimeLabel(site.EndsAt)]));
            }
        });
}
