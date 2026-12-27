using Avalonia.Controls;
using Avalonia.Layout;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace StillDeep.Examples.Camping.Shell.Dialogs;

/// <summary>Choice made (<see cref="Choice.Chosen"/> null for « Aucun emplacement »); null if the dialog is closed without choosing.</summary>
[SignedInPage]
public partial class LocationPickerDialog : PosDialog
{
    public sealed record Choice(StayOccupiedLocation? Chosen);

    /// <param name="occupied">Locations occupied right now (<c>StayService.ListOccupiedLocations</c>).</param>
    /// <param name="current">Location already chosen (its <c>location_id</c>); null without one.</param>
    public LocationPickerDialog(PosContext context, IEnumerable<StayOccupiedLocation> occupied, string? current, string title, string help) : base(context)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        InitializeComponent();
        Title = title;
        Help.Text = help;
        foreach (StayOccupiedLocation location in occupied)
        {
            Button item = new()
            {
                Classes = { location.LocationId == current ? "selected" : "action" },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Content = new TextBlock { Text = Describe(location), TextWrapping = Avalonia.Media.TextWrapping.Wrap },
            };
            item.Click += (_, _) => Close(new Choice(location));
            Locations.Children.Add(item);
        }
        NoneButton.Content = L("Aucun terrain", "No site");
        NoneButton.IsVisible = current is not null;
        NoneButton.Click += (_, _) => Close(new Choice(null));
        CancelButton.Content = L("Annuler", "Cancel");
        CancelButton.Click += (_, _) => Close();
    }

    private string Describe(StayOccupiedLocation location)
        => $"{location.LocationName}   {location.MemberDisplayName}"
            + (location.EndsAt is { } ends ? L(" - jusqu'au ", " - until ") + Screen.Format.DateTimeLabel(ends) : string.Empty);
}
