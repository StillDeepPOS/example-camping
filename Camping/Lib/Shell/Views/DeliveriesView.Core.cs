using StillDeep.Examples.Camping.Common;
using StillDeep.Examples.Camping.Screen;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>Every call the deliveries screen (<see cref="DeliveriesView"/>) makes to the POS core.</summary>
public sealed class DeliveriesCore(PostScreen screen)
{
    private readonly CampDeliveries _deliveries = new(screen.Client);

    /// <summary>Sales of the campground's day that carry the delivery item, latest first.</summary>
    public async Task<IReadOnlyList<CampDelivery>> TodayAsync()
        => await _deliveries.TodayAsync(await PostDays.StartAsync(screen, PostDays.Today(screen)));
}
