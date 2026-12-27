using SimpleCamping.Core;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace SimpleCamping.Forms;

/// <summary>The sites occupied right now, with their guest: where a sale goes.</summary>
[SignedInPage]
public sealed class SiteDialog : Form
{
    private readonly StillDeepPost _post;
    private readonly ListView _sites = Ui.List((Lang.T("Terrain", "Site"), 200), (Lang.T("Client", "Guest"), 220));

    private SiteDialog(StillDeepPost post)
    {
        _post = post;
        Text = Lang.T("Choisir un terrain occupé", "Choose an occupied site");
        Width = 480;
        Height = 460;
        StartPosition = FormStartPosition.CenterParent;
        Button cancel = new() { Text = Lang.T("Annuler", "Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
        CancelButton = cancel;
        _sites.DoubleClick += (_, _) => Choose();
        FlowLayoutPanel buttons = Ui.Row(Ui.Button(Lang.T("Choisir", "Choose"), (_, _) => Choose()), cancel);
        buttons.Dock = DockStyle.Bottom;
        Controls.Add(_sites);
        Controls.Add(buttons);
    }

    public StayOccupiedLocation? Chosen { get; private set; }

    /// <summary>The site chosen, or null.</summary>
    public static StayOccupiedLocation? Choose(IWin32Window? owner, StillDeepPost post)
    {
        using SiteDialog dialog = new(post);
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Chosen : null;
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await Ui.RunAsync(_post, null, async () =>
        {
            foreach (StayOccupiedLocation site in await _post.Stays.OccupiedAsync())
            {
                _sites.Items.Add(new ListViewItem([site.LocationName, site.MemberDisplayName]) { Tag = site });
            }
        });
    }

    private void Choose()
    {
        if (Ui.Selected<StayOccupiedLocation>(_sites) is not { } site) return;
        Chosen = site;
        DialogResult = DialogResult.OK;
    }
}
