// no-double exception (file): sizes on screen (Avalonia double API), no amount.
#pragma warning disable RS0030
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Media.TextFormatting;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using StillDeep.Examples.Camping.Screen;
using StillDeep.Examples.Camping.Shell;
using StillDeep.Examples.Camping.Shell.Chat;
using StillDeep.Examples.Camping.Shell.Dialogs;
using StillDeep.Examples.Camping.Shell.Ui;
using StillDeep.Examples.Camping.Shell.Views;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Tests;

/// <summary>
/// The four posts drawn for real (Avalonia without a window system, their own fonts and colours) over a simulated link
/// (<see cref="Campground"/>): the tabs of each post, nothing cut on a small screen, and what each gesture asks the engine.
/// </summary>
// One Avalonia application per process at a time: the tests that draw screens run one after the other.
[Collection("Avalonia")]
public sealed class CampScreensTests
{
    private const string AnyTab = "";

    public static TheoryData<string, string, int, int, bool, bool> Screens()
    {
        TheoryData<string, string, int, int, bool, bool> data = [];
        foreach (string tab in (string[])["Plan", "Arrivées et départs", "Salle et terrains"])
        {
            data.Add("front-desk", tab, 1024, 768, false, false);
            data.Add("front-desk", tab, 1920, 1080, false, true);
        }
        data.Add("front-desk", "Map", 1280, 800, true, false);
        data.Add("front-desk", "Arrivals and departures", 1280, 800, true, true);
        data.Add("front-desk", "Hall and courts", 1280, 800, true, false);
        data.Add("nightclub", "Entrée", 1024, 768, false, true);
        data.Add("nightclub", "Door", 1920, 1080, true, true);
        data.Add("staff", "Plan", 400, 820, false, false);
        data.Add("staff", "Map", 400, 820, true, true);
        foreach ((string post, string sale) in ((string, string)[])[("store", "Dépanneur"), ("nightclub", "Bar")])
        {
            data.Add(post, sale, 1024, 768, false, post == "nightclub");
            data.Add(post, sale, 1920, 1080, false, post == "nightclub");
        }
        data.Add("store", "Livraisons", 1280, 800, false, false);
        data.Add("store", "Clients", 1024, 768, false, false);
        data.Add("store", "Customers", 1920, 1080, true, true);
        data.Add("staff", "Dépanneur", 400, 820, false, false);
        data.Add("staff", "Livraisons", 400, 820, false, true);
        data.Add("staff", "Clients", 400, 820, false, false);
        return data;
    }

    /// <summary>
    /// No word cut in two, no text past the edge of the window. To look at the screens: SCREENSHOTS=&lt;existing folder&gt;
    /// dotnet test --filter CampScreens
    /// </summary>
    [Theory]
    [MemberData(nameof(Screens))]
    public async Task A_screen_fits_the_windowAsync(string post, string tab, int width, int height, bool english, bool dark)
        => await OnPostAsync(post, tab, width, height, english, dark, Campground.Open(), async shell =>
        {
            string look = $"{width}-{(english ? "en" : "fr")}{(dark ? "-dark" : "")}";
            if (tab is "Plan" or "Map")
            {
                Shoot(shell, $"{post}-camp-{look}");
                Assert.Empty(Faults(shell));
                // In the hand too, the map keeps the width of the screen: its details go under it.
                Assert.True(shell.GetVisualDescendants().OfType<CampMap>().Single().Bounds.Width > width / 2 - 60);
                await ChooseAsync(shell, "Bord du lac", "Lakeside");
                Shoot(shell, $"{post}-zone-{look}");
                await ChooseAsync(shell, "Terrain A-05", "Site A-05");
            }
            if (tab is "Clients" or "Customers")
            {
                Shoot(shell, $"{post}-list-{look}");
                Assert.Empty(Faults(shell));
                await shell.ShowAccountAsync(Guid.Parse(Campground.Marie));
                await SettleAsync(shell);
            }
            if (shell.GetVisualDescendants().OfType<ToggleButton>().FirstOrDefault(b => b.Name == "PhoneCart" && b.IsEffectivelyVisible) is { } cart)
            {
                Shoot(shell, $"{post}-items-{look}");
                Assert.Empty(Faults(shell));
                Click(shell.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("tile")));
                await SettleAsync(shell);
                Click(cart);
                await SettleAsync(shell);
            }
            Shoot(shell, $"{post}-{tab}-{look}");
            Assert.Empty(Faults(shell));
        });

    [Theory]
    [InlineData("front-desk", "Accueil", "Plan|Arrivées et départs|Salle et terrains|Dépanneur|Clients|Factures|Matériel")]
    [InlineData("store", "Dépanneur", "Dépanneur|Livraisons|Clients|Plan|Factures|Matériel")]
    [InlineData("nightclub", "Discothèque", "Entrée|Bar|Clients|Factures|Matériel")]
    [InlineData("staff", "Employés", "Plan|Livraisons|Dépanneur|Clients")]
    public async Task Each_post_opens_with_its_own_tabsAsync(string post, string title, string tabs)
        => await OnPostAsync(post, AnyTab, 1440, 900, false, false, Campground.Open(), shell =>
        {
            Assert.Equal(title, shell.Title);
            Assert.Equal(tabs.Split('|'), shell.FindControl<StackPanel>("TabBar")!.Children.OfType<Button>().Select(TextOf));
            return Task.CompletedTask;
        });

    /// <summary>« View the invoice » opens the Invoices tab: a post without that tab does not offer it.</summary>
    [Theory]
    [InlineData("staff", false)]
    [InlineData("store", true)]
    public async Task A_customer_file_offers_the_invoice_only_where_it_opensAsync(string post, bool offered)
        => await OnPostAsync(post, "Clients", 1440, 900, false, false, Campground.Open(), async shell =>
        {
            await shell.ShowAccountAsync(Guid.Parse(Campground.Marie));
            await SettleAsync(shell);
            CustomersView customers = shell.GetVisualDescendants().OfType<CustomersView>().Single();
            Assert.Equal(offered, customers.FindControl<Button>("InvoiceButton")!.IsVisible);
            Assert.Equal(offered, customers.FindControl<Button>("ReservationInvoiceButton")!.IsVisible);
        });

    /// <summary>A receipt scanned at the sale opens its invoice; a post without the Invoices tab says so instead of staying silent.</summary>
    [Theory]
    [InlineData("staff", false)]
    [InlineData("store", true)]
    public async Task A_scanned_receipt_never_stays_silentAsync(string post, bool opened)
    {
        PostScreenTests.FakeLink link = Campground.Open();
        // Scanned once the sale is on screen: read earlier, the click that opens the tab would come back from the invoice.
        TaskCompletionSource scanned = new(TaskCreationOptions.RunContinuationsAsynchronously);
        link.Live<ScanFeed>(scanned.Task,
            new ScanFeed { Read = new ScanResult { ScanId = "r1", Found = true, Type = ScanType.Receipt, Receipt = new ScanReceipt { TransactionId = Campground.Marie } } });
        await OnPostAsync(post, "Dépanneur", 1440, 900, false, false, link, async shell =>
        {
            bool Opened() => shell.GetVisualDescendants().OfType<HistoryView>().Any(v => v.IsVisible);
            bool Told() => shell.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Name == "NoticeText" && t.IsEffectivelyVisible && t.Text?.StartsWith("Reçu reconnu", StringComparison.Ordinal) == true);
            Assert.False(Opened() || Told());
            scanned.SetResult();
            await PostScreenTests.Eventually(() => Opened() || Told());
            Assert.Equal(opened, Opened());
            Assert.Equal(!opened, Told());
        });
    }

    /// <summary>Sign-in, shift opening and pause share this card: in the hand, it takes the width of the window instead of going past it.</summary>
    [Theory]
    [InlineData(400, 376)]
    [InlineData(480, 456)]
    [InlineData(1024, 520)]
    public async Task The_entry_card_fits_the_windowAsync(int width, int card)
    {
        using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(Headless));
        await session.Dispatch(() =>
        {
            Window window = new() { Width = width, Height = 820, Content = new GateCard { Title = "StillDeep Camping", Subtitle = "Employés", Content = new TextBox() } };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(card, window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_Card").Bounds.Width);
            window.Close();
            return true;
        }, CancellationToken.None);
    }

    /// <summary>A dialog asks for its own right, whoever opens it: the clerk who may search customers but not edit them reads why.</summary>
    [Fact]
    public async Task A_dialog_the_employee_may_not_open_stays_closedAsync()
    {
        SessionState clerk = new()
        {
            User = new UserSummary { UserId = "12", Login = "accueil1", DisplayName = "Camille Accueil" },
            Shift = new Shift { ShiftId = "019a0000-0000-7000-8000-0000000b0001", Status = ShiftStatus.Open },
            Permissions = { "member.search" },
        };
        PostScreenTests.FakeLink link = Campground.Open().Reply<SessionGetRequest, SessionState>(_ => clerk);
        await OnPostAsync("front-desk", string.Empty, 1024, 768, true, false, link, async shell =>
        {
            Assert.Null(await CustomerEditDialog.ShowAsync((PosContext)shell.Tag!, existing: null));
            Assert.Empty(shell.OwnedWindows);
            Assert.Contains(shell.GetVisualDescendants().OfType<TextBlock>(), t => t is { IsEffectivelyVisible: true, Text: "Your account has no access to this screen." });
        });
    }

    /// <summary>A report a colleague shared reads as a button; its press asks the server where it opens, and a refusal reads in the conversation.</summary>
    [Fact]
    public async Task A_shared_report_is_a_button_the_server_answersAsync()
    {
        PostScreenTests.FakeLink link = Campground.Open()
            .Reply<ChatGetStateRequest, ChatState>(_ => new ChatState { Presence = new ChatPresence { UserId = "12", DisplayName = "Marie T." } })
            .Reply<ChatListContactsRequest, ChatListContactsResponse>(_ => new ChatListContactsResponse { Contacts = { new ChatContact { UserId = "40", DisplayName = "Luc Roy", Initials = "LR", IsOnline = true } } })
            .Reply<ChatGetConversationRequest, ChatGetConversationResponse>(_ => new ChatGetConversationResponse
            {
                Messages = { new ChatMessage { MessageId = "m1", SenderUserId = "40", CreatedAt = new() { Seconds = 1_780_000_000 }, Reports = { new ChatReport { Title = "Sales by day", Address = "http://other-computer/reports/1" } } } },
            })
            .Reply<ChatOpenReportRequest, ChatOpenReportResponse>(_ => throw new Grpc.Core.RpcException(new Grpc.Core.Status(Grpc.Core.StatusCode.NotFound, "This report is not in your conversations.")));
        await OnPostAsync("staff", string.Empty, 480, 860, true, false, link, async shell =>
        {
            Click(shell.FindControl<Button>("MessagesButton")!);
            await SettleAsync(shell);
            ListBox contacts = shell.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "Contacts");
            contacts.SelectedIndex = 0;
            await SettleAsync(shell);
            Button report = shell.GetVisualDescendants().OfType<Button>().Single(b => b.DataContext is ReportRow);
            Shoot(shell, "staff-chat-report");
            Assert.Equal("Sales by day", ((Panel)report.Content!).Children.OfType<TextBlock>().Single().Text);
            Click(report);
            await SettleAsync(shell);
            Assert.Equal("http://other-computer/reports/1", Assert.Single(link.Requests.OfType<ChatOpenReportRequest>()).Address);
            Assert.Contains(shell.GetVisualDescendants().OfType<ItemsControl>().Single(i => i.Name == "Messages").ItemsSource!.Cast<Bubble>(), b => b.Failure && b.Text.Contains("not in your conversations", StringComparison.Ordinal));
        });
    }

    /// <summary>A free site is priced by the engine, then booked for the customer chosen and the period shown.</summary>
    [Fact]
    public async Task Booking_from_the_map_sends_the_period_and_the_partyAsync()
    {
        PostScreenTests.FakeLink link = Campground.Open();
        await OnPostAsync("front-desk", "Plan", 1440, 900, false, false, link, async shell =>
        {
            await shell.Cart().ChangeAsync((cartId, _) => shell.Client().Sales.AssociateMemberAsync(new AssociateMemberRequest { CartId = cartId, MemberId = Campground.Marie }).ResponseAsync, create: true);
            await ChooseAsync(shell, "Bord du lac", "Lakeside");
            await ChooseAsync(shell, "Terrain A-05", "Site A-05");
            Click(ButtonOf(shell, "Réserver : 72,00 $ avant taxes"));
            await PostScreenTests.Eventually(() => link.Calls<StayAddRequest>() == 1);
        });

        StayAddRequest booked = Assert.Single(link.Requests.OfType<StayAddRequest>());
        Assert.Equal(("14", "2026-07-17", "2026-07-18", 2), (booked.LocationId, booked.Window.ArrivalDateIso, booked.Window.DepartureDateIso, booked.PartySize));
    }

    /// <summary>The gestures of a stay are those the engine says it would accept (<c>Stay.can_*</c>), not a comparison of dates.</summary>
    [Fact]
    public async Task A_stay_offers_only_what_the_engine_would_acceptAsync()
        => await OnPostAsync("front-desk", "Arrivées et départs", 1440, 900, false, false, Campground.Open(), shell =>
        {
            string[] arriving = GesturesOf(shell, "Arrivals");
            string[] leaving = GesturesOf(shell, "Departures");

            Assert.Equal(["Arrivée", "Prolonger", "Changer de terrain", "Compte"], arriving);
            Assert.Equal(["Départ", "Changer de terrain", "Compte", "Vendre à ce terrain"], leaving.Take(4));
            return Task.CompletedTask;
        });

    /// <summary>An unpaid account stops the departure: it is shown, and nothing is forced without the employee's choice.</summary>
    [Fact]
    public async Task A_departure_with_an_unpaid_account_asks_firstAsync()
    {
        PostScreenTests.FakeLink link = Campground.Open().Reply<StayCheckOutRequest, StayCheckOutResponse>(_ => new StayCheckOutResponse
        {
            Unsettled = new BillingAccount { Balance = new Money { Cents = 7200 }, Invoices = { new Reservation { Number = "RV5000042", BalanceDue = new Money { Cents = 7200 } } } },
        });
        await OnPostAsync("front-desk", "Arrivées et départs", 1440, 900, false, false, link, async shell =>
        {
            Click(shell.GetVisualDescendants().OfType<StackPanel>().Single(p => p.Name == "Departures").GetVisualDescendants().OfType<Button>().First(b => Equals(b.Content, "Départ")));
            await PostScreenTests.Eventually(() => shell.OwnedWindows.Count == 1);
            Window asked = shell.OwnedWindows[0];
            Shoot(asked, "unsettled");
            Assert.Contains(asked.GetVisualDescendants().OfType<TextBlock>(), t => t.Text is { } text && text.Contains("72,00", StringComparison.Ordinal));
            asked.Close();
            Dispatcher.UIThread.RunJobs();
        });

        Assert.All(link.Requests.OfType<StayCheckOutRequest>(), r => Assert.False(r.Force));
    }

    /// <summary>Hours over, booked or held in a cart cannot be touched: the engine says which (<c>past</c>, <c>state</c>, <c>held</c>).</summary>
    [Fact]
    public async Task Only_a_free_hour_can_be_chosenAsync()
    {
        PostScreenTests.FakeLink link = Campground.Open();
        await OnPostAsync("front-desk", "Salle et terrains", 1440, 900, false, false, link, async shell =>
        {
            List<Button> hall = [.. shell.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("hour") && Grid.GetRow(b) == 0)];
            Assert.Equal(15, hall.Count);
            Assert.Equal(["8 h", "9 h", "10 h", "11 h", "15 h", "16 h"], hall.Where(b => !b.IsEnabled).Select(b => (string)b.Content!));
            Click(hall.Single(b => Equals(b.Content, "17 h")));
            await PostScreenTests.Eventually(() => link.Calls<StayQuoteRequest>() == 1);
            Click(shell.GetVisualDescendants().OfType<ToggleButton>().Single(b => Equals(b.Content, "3 h")));
            await PostScreenTests.Eventually(() => link.Calls<StayQuoteRequest>() == 2);
            Shoot(shell, "courts-chosen");
            Assert.Contains(shell.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "PriceText" && t.Text!.Contains("135,00", StringComparison.Ordinal));
        });
        Assert.Equal([1, 3], link.Requests.OfType<StayQuoteRequest>().Select(r => r.Window.Hours));
    }

    /// <summary>A guest of the campground is recognised at the door by the stay the engine finds, not by the screen.</summary>
    [Fact]
    public async Task The_door_says_who_is_staying_tonightAsync()
        => await OnPostAsync("nightclub", "Entrée", 1440, 900, false, true, Campground.Open(), async shell =>
        {
            Click(shell.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("ticket") && TextOf(b) == "Vestiaire"));
            await shell.Cart().ChangeAsync((cartId, _) => shell.Client().Sales.AssociateMemberAsync(new AssociateMemberRequest { CartId = cartId, MemberId = Campground.Marie }).ResponseAsync, create: true);
            await PostScreenTests.Eventually(() => shell.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text is { } text && text.Contains("A-04", StringComparison.Ordinal)));
            Shoot(shell, "door-camper");
            Assert.True(ButtonOf(shell, "Mettre au compte").IsVisible);
        });

    /// <summary>In the hand, the customers table scrolls sideways: its columns still line up from one row to the next.</summary>
    [Fact]
    public async Task The_customers_line_up_in_the_handAsync()
        => await OnPostAsync("staff", "Clients", 480, 860, false, false, Campground.Open(), shell =>
        {
            ListBox members = shell.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "Members");
            double[] phones = [.. members.GetVisualDescendants().OfType<TextBlock>().Where(t => Grid.GetColumn(t) == 1 && t.Text?.Length > 0).Select(t => t.TranslatePoint(default, shell)!.Value.X)];
            Assert.True(phones.Length > 1);
            Assert.Single(phones.Distinct());
            return Task.CompletedTask;
        });

    /// <summary>The server did not answer at the door: the screen never says « not staying here » without having read it.</summary>
    [Fact]
    public async Task The_door_does_not_guess_a_stay_it_could_not_readAsync()
    {
        PostScreenTests.FakeLink link = Campground.Open().Reply<StayCurrentRequest, StayCurrentResponse>(_ => throw Unreachable());
        await OnPostAsync("nightclub", "Entrée", 1440, 900, false, true, link, async shell =>
        {
            Click(shell.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("ticket") && TextOf(b) == "Vestiaire"));
            await CustomerAsync(shell);
            await PostScreenTests.Eventually(() => link.Calls<StayCurrentRequest>() > 0);
            await SettleAsync(shell);
            Shoot(shell, "door-stay-unread");
            Assert.True(Says(shell, "Séjour pas encore vérifié."));
            Assert.False(Says(shell, "Ne loge pas au camping en ce moment."));
        });
    }

    /// <summary>Other dates: the price and the state of the dates before leave at once, and a reading that fails does not bring them back.</summary>
    [Fact]
    public async Task Other_dates_never_keep_the_price_of_the_ones_beforeAsync()
    {
        bool answers = true;
        StayLocationStatesResponse states = new() { Items = { new StayLocationStateEntry { LocationId = "14", State = StayLocationState.Free, Bookable = true } } };
        PostScreenTests.FakeLink link = Campground.Open().Reply<StayLocationStatesRequest, StayLocationStatesResponse>(_ => answers ? states : throw Unreachable());
        await OnPostAsync("front-desk", "Plan", 1440, 900, false, false, link, async shell =>
        {
            await ChooseAsync(shell, "Bord du lac", "Lakeside");
            await ChooseAsync(shell, "Terrain A-05", "Site A-05");
            Assert.True(ButtonOf(shell, "Réserver : 72,00 $ avant taxes").IsVisible);
            answers = false;
            shell.GetVisualDescendants().OfType<CalendarDatePicker>().Single(p => p.Name == "Departure").SelectedDate = new DateTime(2026, 7, 21);
            await SettleAsync(shell);
            Shoot(shell, "map-period-unread");
            Assert.DoesNotContain(shell.GetVisualDescendants().OfType<Button>(), b => b.Content is string text && text.StartsWith("Réserver", StringComparison.Ordinal));
            Assert.Contains(shell.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.StartsWith("Pas encore lu du", StringComparison.Ordinal) == true);
        });
    }

    /// <summary>The figures beside the map count the nights: an hour of volleyball is not a guest on site.</summary>
    [Fact]
    public async Task The_map_counts_the_nights_onlyAsync()
    {
        static Stay Present(string id, StayBookingUnit unit) => new()
        {
            StayId = id, LocationId = unit == StayBookingUnit.Night ? "14" : "41", Kind = "customer", MemberId = Campground.Marie, MemberDisplayName = "Marie", BookingUnit = unit,
            Live = true, InHouse = true, Standing = StayStanding.Staying,
        };
        PostScreenTests.FakeLink link = Campground.Open()
            .Reply<StayListRequest, StayListResponse>(_ => new StayListResponse { Items = { Present("n1", StayBookingUnit.Night), Present("h1", StayBookingUnit.Hour) } });
        await OnPostAsync("front-desk", "Plan", 1440, 900, false, false, link, shell =>
        {
            TextBlock label = shell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "séjour sur place");
            Assert.Equal("1", ((Panel)label.Parent!).Children.OfType<TextBlock>().First().Text);
            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// A sale already in someone's name goes to the site of another guest: the engine keeps its customer, so the employee is asked who
    /// pays before « On account » bills the wrong one.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_sale_to_the_site_of_someone_else_asks_who_paysAsync(bool occupant)
    {
        const string Olivier = "019a0000-0000-7000-8000-0000000f0002";
        Cart sale = new() { CartId = Campground.CartId, Status = CartStatus.Open, MemberId = Olivier, MemberDisplayName = "Olivier Roy" };
        PostScreenTests.FakeLink link = Campground.Open()
            .Reply<CreateCartRequest, CartResponse>(_ => new CartResponse { Cart = sale })
            .Reply<AttachLocationRequest, CartResponse>(request =>
            {
                Cart moved = sale.Clone();
                moved.LocationProductId = request.LocationProductId;
                moved.LocationName = "Terrain A-03";
                return new CartResponse { Cart = moved };
            });
        await OnPostAsync("front-desk", "Arrivées et départs", 1440, 900, false, false, link, async shell =>
        {
            Click(shell.GetVisualDescendants().OfType<StackPanel>().Single(p => p.Name == "Departures").GetVisualDescendants().OfType<Button>().First(b => Equals(b.Content, "Vendre à ce terrain")));
            await PostScreenTests.Eventually(() => shell.OwnedWindows.Count == 1);
            Window asked = shell.OwnedWindows[0];
            asked.UpdateLayout();
            Shoot(asked, "who-pays");
            Assert.Contains(asked.GetVisualDescendants().OfType<TextBlock>(), t => t.Text is { } text && text.Contains("Olivier Roy", StringComparison.Ordinal) && text.EndsWith("Qui paie ?", StringComparison.Ordinal));
            Click(asked.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, occupant ? "Rosalie Gagnon" : "Olivier Roy")));
            await SettleAsync(shell);
        });

        Assert.Equal(occupant ? [Campground.Marie] : [], link.Requests.OfType<AssociateMemberRequest>().Select(r => r.MemberId));
    }

    /// <summary>« On account » waits for the server: it is offered again as soon as the link is back, without touching the cart.</summary>
    [Fact]
    public async Task The_account_is_offered_again_when_the_server_answersAsync()
    {
        HostLinkState state = HostLinkState.Offline;
        PostScreenTests.FakeLink link = Campground.Open().Reply<GetSyncStatusRequest, SyncStatus>(_ => new SyncStatus { Link = state });
        link.Events.Add([new Event { EventId = "l1", RegisterLinkChanged = new RegisterLinkChangedEvent { State = ChatRegisterLinkState.Online } }]);
        await OnPostAsync("store", "Dépanneur", 1440, 900, false, false, link, async shell =>
        {
            Click(shell.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("tile")));
            await SettleAsync(shell);
            Button charge = shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "ChargeButton");
            Assert.True(shell.Cart().HasLines);
            Assert.False(charge.IsEnabled);
            state = HostLinkState.Online;
            link.Open.SetResult();
            await PostScreenTests.Eventually(() => charge.IsEnabled);
        });
    }

    /// <summary>
    /// The employee opened another file while a payment was on its way: that file stays, and the change to give back is told in the
    /// notices of the post, not in the account of someone else.
    /// </summary>
    [Fact]
    public async Task A_payment_that_ends_does_not_replace_the_file_opened_sinceAsync()
    {
        Guid olivier = Guid.Parse("019a0000-0000-7000-8000-0000000f0002");
        MainShell? open = null;
        PostScreenTests.FakeLink link = Campground.Open()
            .Reply<GetPostConfigRequest, PostConfig>(_ => new PostConfig { PaymentMethods = { new PaymentMethodInfo { Code = "cash", DisplayName = "Comptant", IsCash = true, OfferedAtCheckout = true } } });
        link.Reply<BillingPaySettlementRequest, BillingPaySettlementResponse>(_ =>
        {
            open!.ShowAccountAsync(olivier).GetAwaiter().OnCompleted(() => { });
            return new BillingPaySettlementResponse { ChangeDue = new Money { Cents = 150 } };
        });
        await OnPostAsync("front-desk", "Clients", 1440, 900, false, false, link, async shell =>
        {
            open = shell;
            await shell.ShowAccountAsync(Guid.Parse(Campground.Marie));
            await SettleAsync(shell);
            Click(shell.GetVisualDescendants().OfType<WrapPanel>().Single(p => p.Name == "Methods").Children.OfType<Button>().First());
            await PostScreenTests.Eventually(() => shell.OwnedWindows.Count == 1);
            shell.OwnedWindows[0].UpdateLayout();
            Click(shell.OwnedWindows[0].GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Encaisser")));
            await PostScreenTests.Eventually(() => link.Calls<BillingPaySettlementRequest>() == 1);
            await SettleAsync(shell);
            Shoot(shell, "account-other-file");
            Assert.Equal(olivier.ToString(), link.Requests.OfType<BillingGetAccountRequest>().Last().MemberId);
            Assert.DoesNotContain(shell.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "BannerText" && t.IsEffectivelyVisible && t.Text!.Contains("Monnaie", StringComparison.Ordinal));
            Assert.Contains(shell.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text?.Contains("Monnaie à rendre", StringComparison.Ordinal) == true);
        });
    }

    private static Grpc.Core.RpcException Unreachable() => new(new Grpc.Core.Status(Grpc.Core.StatusCode.Unavailable, "server_unreachable"));

    private static bool Says(MainShell shell, string text) => shell.GetVisualDescendants().OfType<TextBlock>().Any(t => t.IsEffectivelyVisible && t.Text?.Contains(text, StringComparison.Ordinal) == true);

    private static Task CustomerAsync(MainShell shell)
        => shell.Cart().ChangeAsync((cartId, _) => shell.Client().Sales.AssociateMemberAsync(new AssociateMemberRequest { CartId = cartId, MemberId = Campground.Marie }).ResponseAsync, create: true);

    // ---- Bench ------------------------------------------------------------------------------------------------------------

    private static async Task OnPostAsync(string post, string tab, int width, int height, bool english, bool dark, PostScreenTests.FakeLink link, Func<MainShell, Task> check)
    {
        PostDesign design = post switch
        {
            "front-desk" => FrontDesk.Program.Design,
            "store" => Store.Program.Design,
            "nightclub" => Nightclub.Program.Design,
            _ => Staff.Program.Design,
        };
        using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(post == "nightclub" ? typeof(NightclubHeadless) : typeof(Headless));
        await session.Dispatch(async () =>
        {
            Application.Current!.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
            Lang lang = english ? Lang.English : Lang.French;
            await using PostScreen screen = await PostScreen.OpenAsync(link, new PostScreenOptions
            {
                PostLabel = "Test",
                StoreName = "Camping StillDeep",
                Culture = lang.Culture,
                Context = SynchronizationContext.Current,
            });
            await using SaleCart cart = SaleCart.Open(screen, autoFinalize: true);
            PosContext context = new(lang, screen, cart) { Design = design };
            MainShell shell = new(context) { WindowState = WindowState.Normal, Width = width, Height = height, MinWidth = 320, MinHeight = 320, Tag = context };
            shell.Show();
            Panel views = shell.FindControl<Panel>("TabViews")!;
            await PostScreenTests.Eventually(() => views.Children.Count > 0);
            if (tab.Length > 0)
            {
                Click(shell.FindControl<StackPanel>("TabBar")!.Children.OfType<Button>().Single(b => TextOf(b) == tab));
            }
            await SettleAsync(shell);
            try
            {
                await check(shell);
            }
            finally
            {
                // What is left to draw ends here: drawn after the application, it would hide why the test failed.
                shell.Close();
                await SettleAsync(shell);
            }
            return true;
        }, CancellationToken.None);
    }

    /// <summary>Readings done, tab slide over, layout up to date.</summary>
    private static async Task SettleAsync(Window window)
    {
        for (int i = 0; i < 6; i++)
        {
            await Task.Delay(60);
            Dispatcher.UIThread.RunJobs();
        }
        window.UpdateLayout();
    }

    /// <summary>Zone or site of the map, by the name it says to a screen reader.</summary>
    private static async Task ChooseAsync(MainShell shell, string french, string english)
    {
        CampMap map = shell.GetVisualDescendants().OfType<CampMap>().Single();
        Button place = map.GetVisualDescendants().OfType<Button>().Single(b =>
            Avalonia.Automation.AutomationProperties.GetName(b) is { } name && (name.StartsWith(french, StringComparison.Ordinal) || name.StartsWith(english, StringComparison.Ordinal)));
        Click(place);
        await SettleAsync(shell);
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static Button ButtonOf(MainShell shell, string text) => shell.GetVisualDescendants().OfType<Button>().Single(b => (b.Content as string)?.Replace('\u00A0', ' ') == text);

    private static string TextOf(Button button) => button.Content as string ?? ((Panel)button.Content!).Children.OfType<TextBlock>().First().Text!;

    private static string[] GesturesOf(MainShell shell, string column)
        => [.. shell.GetVisualDescendants().OfType<StackPanel>().Single(p => p.Name == column).GetVisualDescendants().OfType<Button>().Select(b => (string)b.Content!)];

    private static void Shoot(Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("SCREENSHOTS") is { Length: > 0 } folder) window.CaptureRenderedFrame()?.Save(Path.Combine(folder, name.Replace(' ', '-') + ".png"));
    }

    private static List<string> Faults(MainShell shell)
    {
        List<string> faults = [];
        foreach (TextBlock text in shell.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text)))
        {
            foreach (TextLine line in text.TextLayout.TextLines.SkipLast(1))
            {
                int end = line.FirstTextSourceIndex + line.Length;
                if (!char.IsWhiteSpace(text.Text![end - 1]) && text.Text[end - 1] is not ('-' or '\u200B')) faults.Add($"cut inside a word: {text.Text}");
            }
            // What scrolls sideways goes past the window on purpose.
            if (text.GetVisualAncestors().OfType<ScrollViewer>().Any(s => s.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled)) continue;
            double right = text.TranslatePoint(new Point(text.Bounds.Width, 0), shell)!.Value.X;
            if (right > shell.Bounds.Width) faults.Add($"past the edge: {text.Text}");
        }
        return faults;
    }

    public static class Headless
    {
        public static AppBuilder BuildAvaloniaApp()
            => CampApp.Configure(Lang.French, FrontDesk.Program.Design).UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }

    public static class NightclubHeadless
    {
        public static AppBuilder BuildAvaloniaApp()
            => CampApp.Configure(Lang.French, Nightclub.Program.Design).UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}

/// <summary>What a post window was opened with.</summary>
internal static class ShellBench
{
    public static SaleCart Cart(this MainShell shell) => ((PosContext)shell.Tag!).Cart;

    public static StillDeep.Intelligence.Client.IntelligenceClient Client(this MainShell shell) => ((PosContext)shell.Tag!).Screen.Client;
}
