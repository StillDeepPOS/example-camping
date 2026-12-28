using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Google.Protobuf.WellKnownTypes;
using StillDeep.Examples.Camping.Screen;
using StillDeep.Examples.Camping.Shell;
using StillDeep.Examples.Camping.Shell.Views;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Tests;

/// <summary>
/// A text box and a calendar tell of a change after the code that wrote it has moved on: what the screen writes itself must
/// not pass for a gesture of the employee.
/// </summary>
[Collection("Avalonia")]
public sealed class ChangeNoticeTests
{
    [Fact]
    public async Task A_map_left_on_tonight_follows_the_day_of_the_campgroundAsync()
    {
        TimeSpan later = TimeSpan.Zero;
        DateTime noon = new(2026, 7, 17, 17, 0, 0, DateTimeKind.Utc);
        PostScreenTests.FakeLink link = Campground.Open().Reply<SessionClockRequest, SessionClock>(_ => new SessionClock
        {
            ZonesKnown = true,
            ServerZone = "America/Toronto",
            PostZone = "America/Toronto",
            BusinessDay = "2026-07-17",
            UtcNow = Timestamp.FromDateTime(noon + later),
            MachineOffsetKnown = true,
            MachineOffsetMs = (long)(noon + later - DateTime.UtcNow).TotalMilliseconds,
        });
        link.Events.Add([new Event { EventId = "c1", RegisterClockChanged = new RegisterClockChangedEvent() }]);

        await OnDeskAsync(link, "Plan", async shell =>
        {
            Assert.Equal(1, link.Calls<StayLocationStatesRequest>());
            CalendarDatePicker arrival = Calendar(shell, "Arrival");
            Assert.Equal(new DateTime(2026, 7, 17), arrival.SelectedDate);

            // Midnight passes: the post tells its screens to read the clock again, then the employee comes back to the map.
            later = TimeSpan.FromDays(1);
            int clocks = link.Calls<SessionClockRequest>();
            link.Open.TrySetResult();
            await PostScreenTests.Eventually(() => link.Calls<SessionClockRequest>() > clocks);
            await SettleAsync();
            await Tab(shell, "Dépanneur");
            await Tab(shell, "Plan");

            Assert.Equal(new DateTime(2026, 7, 18), arrival.SelectedDate);
            Assert.Equal(new DateTime(2026, 7, 19), Calendar(shell, "Departure").SelectedDate);
        });
    }

    [Fact]
    public async Task Another_day_of_the_courts_is_read_onceAsync()
    {
        PostScreenTests.FakeLink link = Campground.Open();
        await OnDeskAsync(link, "Salle et terrains", async shell =>
        {
            CourtsView courts = shell.GetVisualDescendants().OfType<CourtsView>().Single();
            int read = link.Calls<StayStateSlotsRequest>();
            courts.FindControl<Button>("NextButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await SettleAsync();
            Assert.Equal(read + 1, link.Calls<StayStateSlotsRequest>());
        });
    }

    [Fact]
    public async Task A_name_searched_with_Enter_keeps_its_resultsAsync()
    {
        Product soap = new() { ProductId = "90", DisplayName = "Savon", ProductKind = "boutique" };
        PostScreenTests.FakeLink link = Campground.Open()
            .Reply<ScanSubmitRequest, ScanResult>(_ => new ScanResult { Code = "sav", Matches = { soap } });
        await OnDeskAsync(link, "Dépanneur", async shell =>
        {
            TextBox box = shell.GetVisualDescendants().OfType<SaleView>().Single().FindControl<TextBox>("ScanBox")!;
            box.Text = "sav";
            await Task.Delay(600);
            int searches = link.Calls<SearchProductsRequest>();
            box.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            await PostScreenTests.Eventually(() => link.Calls<ScanSubmitRequest>() == 1);
            // Past the pause after which a typed name filters the items.
            await Task.Delay(600);
            Assert.Empty(link.Requests.OfType<SearchProductsRequest>().Skip(searches).Select(request => request.Query));
        });
    }

    private static async Task OnDeskAsync(PostScreenTests.FakeLink link, string tab, Func<MainShell, Task> check)
    {
        using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(CampScreensTests.Headless));
        await session.Dispatch(async () =>
        {
            await using PostScreen screen = await PostScreen.OpenAsync(link, new PostScreenOptions
            {
                PostLabel = "Test",
                Culture = Lang.French.Culture,
                Context = SynchronizationContext.Current,
            });
            await using SaleCart cart = SaleCart.Open(screen, autoFinalize: true);
            MainShell shell = new(new PosContext(Lang.French, screen, cart) { Design = FrontDesk.Program.Design });
            shell.Show();
            await PostScreenTests.Eventually(() => shell.FindControl<Panel>("TabViews")!.Children.Count > 0);
            await Tab(shell, tab);
            try
            {
                await check(shell);
            }
            finally
            {
                shell.Close();
                await SettleAsync();
            }
            return true;
        }, CancellationToken.None);
    }

    private static async Task Tab(MainShell shell, string name)
    {
        shell.FindControl<StackPanel>("TabBar")!.Children.OfType<Button>()
            .Single(button => ((Panel)button.Content!).Children.OfType<TextBlock>().First().Text == name)
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await SettleAsync();
    }

    private static CalendarDatePicker Calendar(MainShell shell, string name)
        => shell.GetVisualDescendants().OfType<CalendarDatePicker>().Single(calendar => calendar.Name == name);

    private static async Task SettleAsync()
    {
        for (int i = 0; i < 6; i++)
        {
            await Task.Delay(60);
            Dispatcher.UIThread.RunJobs();
        }
    }
}
