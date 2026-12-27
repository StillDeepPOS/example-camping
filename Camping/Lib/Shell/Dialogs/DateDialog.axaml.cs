using StillDeep.Shared.Access;

namespace StillDeep.Examples.Camping.Shell.Dialogs;

/// <summary>A day to choose (new departure of a stay); null if the dialog is closed without choosing.</summary>
[SignedInPage]
public partial class DateDialog : PosDialog
{
    private DateDialog(PosContext context, string title, string message, string label, DateTime first, string confirm) : base(context)
    {
        InitializeComponent();
        Title = title;
        Message.Text = message;
        DayLabel.Text = label;
        Day.DisplayDateStart = first;
        Day.SelectedDate = first;
        SetFooter(confirm, () =>
        {
            if (Day.SelectedDate is { } day && day.Date >= first) Close((DateTime?)day.Date);
            else Fail(L("Choisissez un jour du calendrier.", "Choose a day of the calendar."));
            return Task.CompletedTask;
        });
    }

    /// <param name="first">First day the calendar offers, proposed at once.</param>
    public static Task<DateTime?> ShowAsync(PosContext context, string title, string message, string label, DateTime first, string confirm)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.ShowDialogAsync<DateTime?>(new DateDialog(context, title, message, label, first, confirm));
    }
}
