using SimpleCamping.Core;
using SimpleCamping.Forms;
using StillDeep.Shared.Access;

namespace SimpleCamping.FrontDesk;

/// <summary>New stay: the nights and the party, then the grid of the sites. A click on a free one puts its stay into the sale.</summary>
[RequiresPermission("sales.create_cart")]
internal sealed class BookingView : UserControl
{
    private readonly StillDeepPost _post;
    private readonly DateTimePicker _arrival = new() { Format = DateTimePickerFormat.Short, Width = 120 };
    private readonly DateTimePicker _departure = new() { Format = DateTimePickerFormat.Short, Width = 120 };
    private readonly NumericUpDown _people = new() { Minimum = 1, Maximum = 20, Value = 2, Width = 60 };
    private readonly FlowLayoutPanel _grid = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private int _lines;

    public BookingView(StillDeepPost post)
    {
        _post = post;
        Controls.Add(_grid);
        Controls.Add(Ui.Row(Captioned(Lang.T("Arrivée", "Arrival"), _arrival), Captioned(Lang.T("Départ", "Departure"), _departure),
            Captioned(Lang.T("Personnes", "People"), _people), Ui.Button(Lang.T("Voir les terrains", "Show the sites"), async (sender, _) => await SearchAsync(sender as Control)),
            Caption(Lang.T("Prix avant taxes", "Prices before taxes"))));
        // Other nights or another party: the grid shown no longer applies.
        _arrival.ValueChanged += (_, _) => ClearGrid();
        _departure.ValueChanged += (_, _) => ClearGrid();
        _people.ValueChanged += (_, _) => ClearGrid();
        post.Sale.Changed += OnSaleChanged;
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        bool dated = await Ui.RunAsync(_post, null, async () =>
        {
            _arrival.Value = await _post.Stays.TodayAsync();
            _departure.Value = _arrival.Value.AddDays(1);
        });
        if (dated) await SearchAsync(null);
    }

    /// <summary>A field that stays beside its caption when the row wraps.</summary>
    private static FlowLayoutPanel Captioned(string text, Control field)
    {
        FlowLayoutPanel pair = new() { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        pair.Controls.AddRange([Caption(text), field]);
        return pair;
    }

    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Padding = new Padding(6, 6, 0, 0) };

    private async Task SearchAsync(Control? button)
        => await Ui.RunAsync(_post, button, async () =>
        {
            (DateTime arrival, DateTime departure, int people) = (_arrival.Value, _departure.Value, (int)_people.Value);
            IReadOnlyList<SiteSquare> squares = await _post.Stays.GridAsync(arrival, departure, people);
            // Dates changed while the engine answered: these squares are for other nights.
            if ((arrival, departure, people) != (_arrival.Value, _departure.Value, (int)_people.Value)) return;
            _grid.SuspendLayout();
            ClearGrid();
            _grid.Controls.AddRange([.. squares.Select(Square)]);
            _grid.ResumeLayout();
        });

    /// <summary>A free site shows its price and is booked by a click; the others are greyed.</summary>
    private Button Square(SiteSquare square)
    {
        string name = square.Site.Code.Length > 0 ? square.Site.Code : square.Site.Name;
        Button button = new() { Text = $"{name}\n{(square.Quote is { } quote ? _post.Format.Money(quote.Total) : Lang.T("Pas libre", "Not free"))}", Size = new Size(96, 64), Enabled = square.Quote is not null };
        if (button.Enabled) button.BackColor = Color.PaleGreen;
        button.Click += async (_, _) => await BookAsync(button, square.Site.LocationId);
        return button;
    }

    /// <summary>The sale now holds the site: the grid is read again.</summary>
    private async Task BookAsync(Button button, string locationId)
    {
        if (await Ui.RunAsync(_post, button, () => _post.Stays.BookAsync(locationId, _arrival.Value, _departure.Value, (int)_people.Value))) await SearchAsync(null);
    }

    /// <summary>A line taken out, or a sale cancelled, may have given a site back.</summary>
    private async void OnSaleChanged()
    {
        int before = _lines;
        _lines = _post.Sale.Current?.Lines.Count ?? 0;
        if (_lines < before && _grid.Controls.Count > 0) await SearchAsync(null);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _post.Sale.Changed -= OnSaleChanged;
        base.Dispose(disposing);
    }

    private void ClearGrid()
    {
        Control[] shown = [.. _grid.Controls.Cast<Control>()];
        _grid.Controls.Clear();
        foreach (Control square in shown) square.Dispose();
    }
}
