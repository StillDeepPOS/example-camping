using SimpleCamping.Core;

namespace SimpleCamping.Forms;

/// <summary>Asks for a day.</summary>
public static class DateDialog
{
    /// <summary>The day chosen, or null when cancelled.</summary>
    public static DateTime? Ask(IWin32Window? owner, string title, DateTime proposed)
    {
        using Form dialog = new() { Text = title, Width = 340, Height = 140, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog };
        DateTimePicker day = new() { Format = DateTimePickerFormat.Long, Width = 300, Value = proposed };
        Button ok = new() { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        Button cancel = new() { Text = Lang.T("Annuler", "Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        FlowLayoutPanel buttons = Ui.Row(ok, cancel);
        buttons.Dock = DockStyle.Bottom;
        dialog.Controls.Add(Ui.Row(day));
        dialog.Controls.Add(buttons);
        return dialog.ShowDialog(owner) == DialogResult.OK ? day.Value.Date : null;
    }
}
