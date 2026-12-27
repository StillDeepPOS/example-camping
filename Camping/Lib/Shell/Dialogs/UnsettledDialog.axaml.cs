using Avalonia.Controls;
using StillDeep.Intelligence.Contracts.V1;
using StillDeep.Shared.Access;

namespace StillDeep.Examples.Camping.Shell.Dialogs;

/// <summary>
/// Departure refused while the account is not at zero (<c>StayCheckOutResponse.unsettled</c>): the invoices, then the choice.
/// Leaving anyway asks for the manager's right (<c>stay.checkout_unpaid</c>).
/// </summary>
[RequiresPermission("stay.manage")]
public partial class UnsettledDialog : PosDialog
{
    private const string LeaveUnpaid = "stay.checkout_unpaid";

    /// <summary>What the employee decides; nothing when the dialog is closed.</summary>
    public enum Decision
    {
        None,
        Pay,
        Leave,
    }

    private UnsettledDialog(PosContext context, Stay stay, BillingAccount account) : base(context)
    {
        InitializeComponent();
        Title = L("Compte à payer avant le départ", "Account to settle before leaving");
        Message.Text = L($"{stay.MemberDisplayName}, {StayText.Where(stay)} : le compte n'est pas à zéro.", $"{stay.MemberDisplayName}, {StayText.Where(stay)}: the account is not at zero.");
        foreach (Reservation invoice in account.Invoices)
        {
            TextBlock amount = new() { Text = Screen.Format.Money(invoice.BalanceDue), FontWeight = Avalonia.Media.FontWeight.SemiBold };
            Grid.SetColumn(amount, 1);
            string where = invoice.LocationName.Length > 0 ? " · " + invoice.LocationName : string.Empty;
            Invoices.Children.Add(new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                Children = { new TextBlock { Text = $"{invoice.Number} · {Screen.Format.DateTimeLabel(invoice.OpenedAt)}{where}" }, amount },
            });
        }
        Total.Text = L("À payer : ", "To pay: ") + Screen.Format.Money(account.Balance);
        BackButton.Content = L("Retour", "Back");
        BackButton.Click += (_, _) => Close(Decision.None);
        LeaveButton.Content = L("Partir sans payer", "Leave without paying");
        LeaveButton.IsVisible = Screen.Can(LeaveUnpaid);
        LeaveButton.Click += (_, _) => Close(Decision.Leave);
        PayButton.Content = L("Payer le compte", "Pay the account");
        PayButton.Click += (_, _) => Close(Decision.Pay);
    }

    public static Task<Decision> ShowAsync(PosContext context, Stay stay, BillingAccount account)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(stay);
        ArgumentNullException.ThrowIfNull(account);
        return context.ShowDialogAsync<Decision>(new UnsettledDialog(context, stay, account));
    }
}
