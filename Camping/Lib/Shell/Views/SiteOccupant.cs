using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>
/// A sale that already has a customer keeps them when it goes to a site, even to the site of someone else
/// (<c>SalesService.AttachLocation</c>): « On account » would then bill the wrong guest. The employee says who pays.
/// </summary>
internal static class SiteOccupant
{
    /// <summary>
    /// Asks whether the occupant of the site just chosen becomes the customer of the sale, when it has another one. Nothing is
    /// asked when the occupant is already the customer: a sale without one took them.
    /// </summary>
    public static async Task AskAsync(PosContext context, string occupantId, string occupant, string site, Func<string, Task<CartResponse?>> setCustomer)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(setCustomer);
        if (occupantId.Length == 0 || context.Shell is not { } shell || context.Cart.Current is not { MemberId.Length: > 0 } sale
            || string.Equals(sale.MemberId, occupantId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        Lang lang = context.Lang;
        if (await shell.ConfirmAsync(lang.L("Client de la vente", "Customer of the sale"),
                lang.L($"La vente est au nom de {sale.MemberDisplayName}, mais {site} est occupé par {occupant}. Qui paie ?",
                    $"The sale is in the name of {sale.MemberDisplayName}, but {site} is occupied by {occupant}. Who pays?"),
                occupant, sale.MemberDisplayName))
        {
            await setCustomer(occupantId);
        }
    }
}
