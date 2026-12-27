using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Common;

/// <summary>
/// Order to bring to a site: one of today's sales that carries the delivery line; <see cref="At"/> in UTC.
/// </summary>
public sealed record CampDelivery(
    Guid TransactionId, string InvoiceNumber, Timestamp At, string Location, string Customer, bool Paid, long TotalCents, IReadOnlyList<string> Items);

/// <summary>
/// Today's deliveries, from the contract's history (<c>SalesService.SearchTransactions</c>, <c>GetTransaction</c>): the
/// day's sales and charges to an account attached to a site, not voided, that carry the delivery item. Site and items
/// come in the language of the contract client (the screen's); delivery and tip are recognised by their item (<see
/// cref="CampItems.DeliverySku"/>, <see cref="CampItems.TipSku"/>), never by the printed name.
/// </summary>
public sealed class CampDeliveries(IntelligenceClient client)
{
    /// <summary>Largest history page the engine returns at once.</summary>
    private const int Page = 100;

    /// <summary>
    /// Sales and charges since <paramref name="from"/> (start of the campground's day, UTC) that carry the delivery
    /// line, latest first.
    /// </summary>
    public async Task<IReadOnlyList<CampDelivery>> TodayAsync(Timestamp from, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(from);
        List<TransactionSummary> candidates = [];
        for (int page = 1; ; page++)
        {
            SearchTransactionsResponse found = await client.Sales.SearchTransactionsAsync(new SearchTransactionsRequest
            {
                DateFrom = from,
                Pagination = new Pagination { Page = page, PageSize = Page },
            }, cancellationToken: ct).ConfigureAwait(false);
            candidates.AddRange(found.Items.Where(t => t.Type == "sale" && t.LocationProductId.Length > 0 && t.CancelledAt is null));
            if (found.Items.Count == 0 || found.PageInfo is not { TotalPages: > 0 } info || page >= info.TotalPages) break;
        }
        if (candidates.Count == 0) return [];
        string delivery = (await client.Catalog.GetItemAsync(new GetItemRequest { Sku = CampItems.DeliverySku }, cancellationToken: ct).ConfigureAwait(false)).ProductId;
        string tip = await TipAsync(ct).ConfigureAwait(false);
        List<CampDelivery> deliveries = [];
        foreach (TransactionSummary sale in candidates.DistinctBy(t => t.TransactionId))
        {
            Transaction detail = (await client.Sales.GetTransactionAsync(new GetTransactionRequest { TransactionId = sale.TransactionId }, cancellationToken: ct)
                .ConfigureAwait(false)).Transaction;
            if (detail is null || !detail.Lines.Any(l => l.ProductId == delivery)) continue;
            List<string> items = [.. detail.Lines
                .Where(l => l.ProductId != delivery && l.ItemKind != "tip" && (tip.Length == 0 || l.ProductId != tip) && !l.HiddenOnReceipt)
                .Select(l => (Units: ScreenFormat.Units(l.Quantity), l.DisplayName))
                .Select(l => l.Units == 1 ? l.DisplayName : $"{l.Units:0.###} x {l.DisplayName}")];
            deliveries.Add(new CampDelivery(ContractIds.ToGuid(sale.TransactionId), sale.InvoiceNumber, sale.OpenedAt ?? sale.FinalizedAt ?? new Timestamp(),
                sale.LocationName, sale.MemberDisplayName, sale.Status == "completed", sale.GrandTotal?.Cents ?? 0, items));
        }
        return [.. deliveries.OrderByDescending(d => d.At)];
    }

    /// <summary>The delivery tip item; empty when the catalogue has none.</summary>
    private async Task<string> TipAsync(CancellationToken ct)
    {
        try
        {
            return (await client.Catalog.GetItemAsync(new GetItemRequest { Sku = CampItems.TipSku }, cancellationToken: ct).ConfigureAwait(false)).ProductId;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            return string.Empty;
        }
    }
}
