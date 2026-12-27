using SimpleCamping.Core;
using SimpleCamping.Forms;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace SimpleCamping.FrontDesk;

/// <summary>
/// The guests expected, on site or leaving, from yesterday to tomorrow. The buttons follow what the engine says of the stay
/// selected (<c>can_check_in</c>, <c>can_check_out</c>, <c>can_extend</c>).
/// </summary>
[RequiresPermission("stay.manage")]
internal sealed class StaysView : UserControl
{
    private readonly StillDeepPost _post;
    private readonly ListView _stays = Ui.List((Lang.T("Terrain", "Site"), 80), (Lang.T("Client", "Guest"), 180), (Lang.T("Arrivée", "Arrival"), 150),
        (Lang.T("Départ", "Departure"), 150), (Lang.T("État", "Status"), 160));
    private readonly Button _arrived;
    private readonly Button _leaves;
    private readonly Button _extend;
    private Transaction? _shownSale;

    public StaysView(StillDeepPost post)
    {
        _post = post;
        _arrived = Ui.Button(Lang.T("Arrivé", "Arrived"), OnArrived);
        _leaves = Ui.Button(Lang.T("Départ", "Check out"), OnLeaves);
        _extend = Ui.Button(Lang.T("Prolonger…", "More nights…"), OnExtend);
        FlowLayoutPanel buttons = Ui.Row(_arrived, _leaves, _extend, Ui.Button(Lang.T("Actualiser", "Refresh"), async (_, _) => await LoadAsync()));
        buttons.Dock = DockStyle.Bottom;
        Controls.Add(_stays);
        Controls.Add(buttons);
        _stays.SelectedIndexChanged += (_, _) => ShowButtons();
        ShowButtons();
        // A sale just paid may hold a new stay or more nights: the list follows.
        post.Sale.Changed += OnSaleChanged;
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await LoadAsync();
    }

    private async Task LoadAsync()
        => await Ui.RunAsync(_post, null, async () =>
        {
            IReadOnlyList<Stay> stays = await _post.Stays.AroundTodayAsync();
            _stays.BeginUpdate();
            _stays.Items.Clear();
            foreach (Stay stay in stays)
            {
                _stays.Items.Add(new ListViewItem([stay.LocationCode, stay.MemberDisplayName, _post.Format.DateTimeLabel(stay.StartsAt),
                    stay.EndsAt is null ? string.Empty : _post.Format.DateTimeLabel(stay.EndsAt), StandingText(stay.Standing)]) { Tag = stay });
            }
            _stays.EndUpdate();
            ShowButtons();
        });

    private static string StandingText(StayStanding standing) => standing switch
    {
        StayStanding.Upcoming => Lang.T("À venir", "Upcoming"),
        StayStanding.Arriving => Lang.T("Arrivée attendue", "Expected"),
        StayStanding.Missed => Lang.T("Ne s'est pas présenté", "Did not show up"),
        StayStanding.Staying => Lang.T("Sur place", "On site"),
        StayStanding.Departing => Lang.T("Part aujourd'hui", "Leaves today"),
        StayStanding.Overdue => Lang.T("Départ en retard", "Late to leave"),
        StayStanding.Over => Lang.T("Terminé", "Over"),
        _ => string.Empty,
    };

    private void ShowButtons()
    {
        Stay? stay = Ui.Selected<Stay>(_stays);
        _arrived.Enabled = stay is { CanCheckIn: true };
        _leaves.Enabled = stay is { CanCheckOut: true };
        _extend.Enabled = stay is { CanExtend: true };
    }

    private async void OnArrived(object? sender, EventArgs e)
    {
        if (Ui.Selected<Stay>(_stays) is not { } stay) return;
        await Ui.RunAsync(_post, null, () => _post.Stays.CheckInAsync(stay.StayId));
        await LoadAsync();
    }

    /// <summary>The engine keeps a guest who still owes something: the amount is shown, and nothing changed.</summary>
    private async void OnLeaves(object? sender, EventArgs e)
    {
        if (Ui.Selected<Stay>(_stays) is not { } stay) return;
        await Ui.RunAsync(_post, null, async () =>
        {
            if (await _post.Stays.CheckOutAsync(stay.StayId) is { } unsettled)
            {
                Ui.Info(Lang.T($"Compte à régler avant le départ : {_post.Format.Money(unsettled.Balance)}",
                    $"Account to settle before leaving: {_post.Format.Money(unsettled.Balance)}"));
            }
        });
        await LoadAsync();
    }

    /// <summary>The extra nights go into the sale, at the price of the engine.</summary>
    private async void OnExtend(object? sender, EventArgs e)
    {
        if (Ui.Selected<Stay>(_stays) is not { EndsAt: { } ends } stay) return;
        DateTime leaves = _post.Format.Wall(ends).Date;
        if (DateDialog.Ask(FindForm(), Lang.T("Nouveau jour de départ", "New departure day"), leaves.AddDays(1)) is not { } departure) return;
        await Ui.RunAsync(_post, null, () => _post.Stays.ExtendAsync(stay.StayId, departure));
    }

    private async void OnSaleChanged()
    {
        if (_post.Sale.LastSale is not { } sold || ReferenceEquals(sold, _shownSale)) return;
        _shownSale = sold;
        await LoadAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _post.Sale.Changed -= OnSaleChanged;
        base.Dispose(disposing);
    }
}
