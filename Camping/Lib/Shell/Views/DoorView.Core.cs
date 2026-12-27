using StillDeep.Examples.Camping.Common;
using StillDeep.Examples.Camping.Screen;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>
/// Every call the door of the nightclub (<see cref="DoorView"/>) makes to the POS core; what goes into the sale uses the
/// sale's own calls (<see cref="SaleCore"/>).
/// </summary>
public sealed class DoorCore(PostScreen screen, SaleCart cart)
{
    public SaleCore Sale { get; } = new(screen, cart);

    /// <summary>The admissions and the coat check, at today's price.</summary>
    public async Task<IReadOnlyList<Product>> ItemsAsync()
    {
        List<Product> items = [];
        foreach (string sku in (string[])[CampItems.CamperAdmissionSku, CampItems.NightAdmissionSku, CampItems.CoatCheckSku]) items.Add(await Sale.ItemBySkuAsync(sku));
        return items;
    }

    /// <summary>The stay the customer occupies right now; null for a visitor.</summary>
    public async Task<Stay?> CurrentStayAsync(string memberId)
        => (await screen.Client.Stay.GetCurrentStayAsync(new StayCurrentRequest { MemberId = memberId })).Stay;
}
