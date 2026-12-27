using StillDeep.Intelligence.Contracts.V1;

namespace SimpleCamping.Core;

/// <summary>
/// The door of the nightclub: admissions and coat check are items of the catalogue, sold with the drinks in the same sale.
/// The engine refuses the camper admission to anyone who is not staying at the campground right now.
/// </summary>
public sealed class Nightclub(StillDeepPost post)
{
    /// <summary>Codes of the items sold at the door: camper, visitor, coat check.</summary>
    private static readonly string[] DoorItems = ["ENTREE-CAMPEUR", "ENTREE-SOIREE", "VESTIAIRE"];

    /// <summary>The admissions and the coat check, at the price of the moment (<c>CatalogService.GetProductBySku</c>).</summary>
    public async Task<IReadOnlyList<Product>> DoorItemsAsync()
    {
        List<Product> items = [];
        foreach (string sku in DoorItems) items.Add(await post.Client.Catalog.GetProductBySkuAsync(new GetProductRequest { Sku = sku }));
        return items;
    }

    /// <summary>The stay a customer occupies right now, or null for a visitor (<c>StayService.GetCurrentStay</c>).</summary>
    public async Task<Stay?> CurrentStayAsync(string memberId)
        => (await post.Client.Stay.GetCurrentStayAsync(new StayCurrentRequest { MemberId = memberId })).Stay;
}
