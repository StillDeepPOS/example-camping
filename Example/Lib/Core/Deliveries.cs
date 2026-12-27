using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;

namespace SimpleCamping.Core;

/// <summary>An order to bring to a site: the sale, and what is in it.</summary>
public sealed record Delivery(TransactionSummary Sale, IReadOnlyList<string> Items);

/// <summary>
/// Orders to bring to a site today: the sales attached to a site that carry the delivery item. StillDeep has no
/// « delivered » state, so this list is what was ordered, not what is left to do.
/// </summary>
public sealed class Deliveries(StillDeepPost post)
{
    private const string DeliverySku = "LIVRAISON";

    /// <summary>Today's deliveries, latest first (<c>SalesService.SearchTransactions</c>, then <c>GetTransaction</c>).</summary>
    public async Task<IReadOnlyList<Delivery>> TodayAsync()
    {
        DateTime today = await post.Stays.TodayAsync();
        SearchTransactionsRequest request = new()
        {
            DateFrom = (await post.Stays.MidnightsAsync(today))[0],
            Pagination = new Pagination { Page = 1, PageSize = 100 },
        };
        List<TransactionSummary> sales = [];
        while (true)
        {
            SearchTransactionsResponse page = await post.Client.Sales.SearchTransactionsAsync(request);
            sales.AddRange(page.Items.Where(t => t.Type == "sale" && t.LocationProductId.Length > 0 && t.CancelledAt is null));
            if (page.Items.Count == 0 || request.Pagination.Page >= (page.PageInfo?.TotalPages ?? 1)) break;
            request.Pagination.Page++;
        }
        if (sales.Count == 0) return [];

        string delivery = (await post.Client.Catalog.GetProductBySkuAsync(new GetProductRequest { Sku = DeliverySku })).ProductId;
        List<Delivery> found = [];
        foreach (TransactionSummary sale in sales.OrderByDescending(s => s.OpenedAt ?? s.FinalizedAt))
        {
            Transaction detail = (await post.Client.Sales.GetTransactionAsync(new GetTransactionRequest { TransactionId = sale.TransactionId })).Transaction;
            if (!detail.Lines.Any(l => l.ProductId == delivery)) continue;
            found.Add(new Delivery(sale, [.. detail.Lines
                .Where(l => l.ProductId != delivery && l.ItemKind != "tip" && !l.HiddenOnReceipt)
                .Select(l => $"{post.Format.Quantity(l.Quantity, l.SaleUnit)} {l.DisplayName}")]));
        }
        return found;
    }
}
