# Graph Report - example-camping  (2026-12-27)

## Corpus Check
- 283 files · ~159,250 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 79 file(s) not represented in the graph (top: .axaml 47, .nupkg 16, (none) 4)
- WARNING: 79 of 369 files seen (21%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 3578 nodes · 11260 edges · 169 communities (108 shown, 61 thin omitted)
- Extraction: 90% EXTRACTED · 10% INFERRED · 0% AMBIGUOUS · INFERRED: 1076 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- PostScreen
- StillDeep.Intelligence.Client
- Fact
- StillDeep.Intelligence.Contracts.V1
- StillDeep.Examples.Camping.Screen
- Task
- SaleCart
- Lang
- StillDeepPost
- SitePlan
- IReadOnlyList
- CustomersView
- PaymentView
- CampGuide
- SaleView
- StayLocation
- stilldeep_shared_access
- Campground.Open
- CustomerFilesTab
- Stay
- OrderCart
- BookingsTests
- PostDesign
- CampScreensTests
- Sale
- Bookings
- Ui.RunAsync
- FakeLink
- SessionState
- CampPost
- SiteLanguage
- RoutedEventArgs
- CancellationToken
- HistoryView
- DiscountDialog
- AccountPanel
- HistoryTests
- SiteStaysTests.Sites_show_their_state_and_the_price_the_engine_quotesAsync
- Order
- check-extra.py
- PosDialog.L
- StillDeepPost.StillDeepPost
- DevicesView
- StaysView
- Theory
- Program.Main
- RefundCreditOffer
- ShiftCloseDialog
- ProcessPaymentRequest
- CustomerCardOffer
- PosContext
- CourtsView
- GuestAccountTests.A_session_the_server_forgot_is_not_an_empty_accountAsync
- SiteContract
- PostWindow
- StillDeep.Examples.Camping.Shell.Ui
- ShiftOpenView
- ChatPanel
- MissingExtension
- RefundDialog
- Lang.T
- CampApp.cs
- Member
- LoginView
- Nightclub
- FakeLink
- RefundDialog.PreviewAsync
- Interaction
- CampTabs
- SaleReceipt
- SaleView.OnScannedAsync
- Account.razor
- PosDialog
- PosView
- Components/_Imports.razor
- CampApp
- MainShell
- SessionAccess.CanView
- Product
- CustomersView.SelectPurchaseAsync
- BookingView
- RefundOfferWatch
- SaleView.RunAsync
- CartLine
- StillDeep.Examples.Camping.slnx
- ChatCore
- ReaderRow
- PrinterRow
- Components/Pages/Home.razor
- StillDeep Camping
- AGENTS.md
- SaleView.LoadCatalogAsync
- ReservationCancel
- MainShell.MainShell
- CampMap
- SignIn.razor
- TileArt
- ChatPanel.RenderConversation
- ChatPanel.Render
- ChatText
- Lang.TryRead
- GateCard
- IOptions
- OrderPage.razor
- CampMark
- Window
- Delivery.razor
- Facilities.razor
- SitePage.razor
- Book.razor
- SitePlanTests
- RefundDialog.TryPicks
- StillDeep.Examples.Camping.Tests.csproj
- PauseView
- ChatProductSearch.FindAsync
- Icon
- ShiftPickerDialog.LoadAsync
- Zone.razor
- Guests
- StillDeep.Examples.Camping.Common
- RefundDraft
- MainShell.OfferDuplicateAsync
- StillDeep.Examples.Camping.Shell.csproj
- MediaImage
- CustomersCore
- Guide.razor
- StayDates
- CatalogView
- README.md
- HostLinkState
- Bookings
- CustomerFiles
- SplitDialog.ConfirmAsync
- Messages
- SimpleCamping.Core.csproj
- DemoIdentityLoadTests
- MainShell.OnNoticeAsync
- ThemeStore
- StayOccupiedLocation
- TableHead
- StaticIntegrity
- Availability.NightsAsync
- TestCard
- SiteThemeTests
- ChatPeer
- Website/_Imports.razor
- StillDeep.Examples.Camping.Website.Tests.csproj
- StillDeep.Examples.Camping.FrontDesk.csproj
- CardSaleProblem
- StillDeep.Examples.Camping.Nightclub.csproj
- StillDeep.Examples.Camping.Staff.csproj
- StillDeep.Examples.Camping.Store.csproj
- guide.js
- CustomersView.PurchaseOf
- Routes.razor
- Pages/App.razor
- .mcp.json
- run.sh

## God Nodes (most connected - your core abstractions)
1. `StillDeep.Intelligence.Contracts.V1` - 139 edges
2. `SaleView` - 136 edges
3. `PostScreen` - 122 edges
4. `MainShell` - 84 edges
5. `CustomersView` - 83 edges
6. `StillDeep.Examples.Camping.Screen` - 76 edges
7. `StillDeep.Intelligence.Client` - 76 edges
8. `Bookings` - 76 edges
9. `SaleCart` - 75 edges
10. `StillDeepPost` - 66 edges

## Surprising Connections (you probably didn't know these)
- `Règles des écrans` --references--> `PosView`  [INFERRED]
  README.fr.md → Camping/Lib/Shell/PosView.cs
- `Rules for screens` --references--> `PosView`  [INFERRED]
  README.md → Camping/Lib/Shell/PosView.cs
- `Build and test` --references--> `Nightclub`  [INFERRED]
  AGENTS.md → Example/Lib/Core/Nightclub.cs
- `What this repository is` --references--> `PostScreen`  [INFERRED]
  AGENTS.md → Camping/Lib/Screen/PostScreen.cs
- `Communiquer avec le serveur` --references--> `PostScreen`  [INFERRED]
  README.fr.md → Camping/Lib/Screen/PostScreen.cs

## Import Cycles
- None detected.

## Communities (169 total, 61 thin omitted)

### Community 0 - "PostScreen"
Cohesion: 0.05
Nodes (20): CustomerFileContent, PostScreen, BadgeWait, Chat, Client, Clock, DisplayLocale, Events (+12 more)

### Community 1 - "StillDeep.Intelligence.Client"
Cohesion: 0.06
Nodes (6): StillDeep.Examples.Camping.Website.Tests, StillDeep.Examples.Camping.Website.Site, StillDeep.Examples.Camping.Common, Google.Protobuf.WellKnownTypes.Timestamp, Microsoft.Extensions.Options, StillDeep.Intelligence.Client

### Community 2 - "Fact"
Cohesion: 0.10
Nodes (11): PostScreenOptions, Context, Culture, Deliver, DisplayLocale, Fault, PostLabel, StoreName (+3 more)

### Community 3 - "StillDeep.Intelligence.Contracts.V1"
Cohesion: 0.05
Nodes (7): SiteOccupant, StillDeep.Examples.Camping.Shell.Chat, StillDeep.Examples.Camping.Shell.Dialogs, StillDeep.Examples.Camping.Tests, StillDeep.Examples.Camping.Shell, StillDeep.Intelligence.Contracts.V1, PosDialogTests

### Community 6 - "SaleCart"
Cohesion: 0.07
Nodes (15): InvoiceSearchResult, SaleCart, Ask, AutoFinalize, CartId, Current, HasCart, HasLines (+7 more)

### Community 7 - "Lang"
Cohesion: 0.06
Nodes (12): Lang, Culture, IsEnglish, Names, LinkWords, SaleWords, StartupStep, StatusText (+4 more)

### Community 8 - "StillDeepPost"
Cohesion: 0.05
Nodes (20): StillDeepPost, Catalog, Client, Customers, Deliveries, Employees, Format, Local (+12 more)

### Community 9 - "SitePlan"
Cohesion: 0.09
Nodes (15): MapBox, MapDrawing, MapFit, MapPoint, PlanSite, PlanZone, SiteFacts, SitePlan (+7 more)

### Community 10 - "IReadOnlyList"
Cohesion: 0.09
Nodes (9): CampDeliveries, CampDelivery, CampItems, PostDays, StaysCore, Today, Delivery, SiteSquare (+1 more)

### Community 11 - "CustomersView"
Cohesion: 0.08
Nodes (9): CustomerChoice, Customers, CustomersView, OpensInvoices, PickMode, SelectedId, SelectedReservation, SelectedRow (+1 more)

### Community 12 - "PaymentView"
Cohesion: 0.12
Nodes (7): CampPayments, TipDialog, PaymentView, Active, Current, LineArt, Visible

### Community 13 - "CampGuide"
Cohesion: 0.08
Nodes (12): CampGuide, Places, Projection, Sites, GuideFix, GuidePoint, Spot, MediaCore (+4 more)

### Community 14 - "SaleView"
Cohesion: 0.11
Nodes (3): SaleView, Current, SelectedLine

### Community 15 - "StayLocation"
Cohesion: 0.12
Nodes (4): CustomerText, ScreenCulture, SiteRates, MapView

### Community 16 - "stilldeep_shared_access"
Cohesion: 0.10
Nodes (8): SimpleCamping.Nightclub, SimpleCamping.Staff, SimpleCamping.FrontDesk, SimpleCamping.Store, SimpleCamping.Forms, SimpleCamping.Core, Program, Program

### Community 18 - "CustomerFilesTab"
Cohesion: 0.09
Nodes (8): ListOrder, Names, CustomerFilesTab, CanAdd, MaxUploadBytes, Selected, FileRow, CustomerFilesCore

### Community 19 - "Stay"
Cohesion: 0.11
Nodes (6): StayText, StayRow, CustomerHistory, StayGestures, Lang, StaysView

### Community 20 - "OrderCart"
Cohesion: 0.10
Nodes (16): ExampleExtensions, DeliveryCatalog, OrderCart, Cart, CartId, FinalizeKey, GuestToken, Labels (+8 more)

### Community 22 - "PostDesign"
Cohesion: 0.06
Nodes (23): Program, Design, PostDesign, DefaultTheme, Handheld, Header, Logo, LogoSaysName (+15 more)

### Community 24 - "Sale"
Cohesion: 0.11
Nodes (5): Sale, Ask, Current, InPayment, LastSale

### Community 25 - "Bookings"
Cohesion: 0.14
Nodes (3): Bookings, LoopLogger, GuestSession

### Community 27 - "FakeLink"
Cohesion: 0.09
Nodes (9): FakeLink, Events, Headers, Open, Requests, Stream, Current, Reader (+1 more)

### Community 28 - "SessionState"
Cohesion: 0.16
Nodes (3): PostChat, WholeCustomerFile, ChatTests

### Community 29 - "CampPost"
Cohesion: 0.06
Nodes (18): CampHealthCheck, CampOptions, HoldMinutes, Name, PathBase, PaymentMethodCode, PostId, ServerAddress (+10 more)

### Community 30 - "SiteLanguage"
Cohesion: 0.08
Nodes (7): SiteLanguage, Code, Current, IsEnglish, Tag, Words, SiteLanguageTests

### Community 31 - "RoutedEventArgs"
Cohesion: 0.10
Nodes (3): DoorView, DoorCore, Sale

### Community 32 - "CancellationToken"
Cohesion: 0.14
Nodes (9): SiteRefusal, Code, PageContract, Client, Culture, Format, Plan, Refusals (+1 more)

### Community 33 - "HistoryView"
Cohesion: 0.13
Nodes (4): HistoryView, InvoiceLine, InvoiceRow, HistoryCore

### Community 34 - "DiscountDialog"
Cohesion: 0.11
Nodes (8): DiscountEntry, Cents, Percent, PercentMillionths, DiscountDialog, Choice, ReasonMissing, ReasonText

### Community 38 - "Order"
Cohesion: 0.06
Nodes (32): Order, Discount, FinishedAt, Gate, HeldUntil, InvoiceIds, InvoiceNumbers, Kind (+24 more)

### Community 39 - "check-extra.py"
Cohesion: 0.13
Nodes (14): main(), run(), git(), main(), mask(), outgoing(), private_values(), commit_problems() (+6 more)

### Community 40 - "PosDialog.L"
Cohesion: 0.14
Nodes (5): CustomerEditDialog, FileEditDialog, HeldCartsDialog, QuantityDialog, TextPromptDialog

### Community 41 - "StillDeepPost.StillDeepPost"
Cohesion: 0.08
Nodes (11): Customers, Deliveries, Employees, DemoPassword, SignedIn, ShiftDesk, CanResumeHere, Current (+3 more)

### Community 43 - "StaysView"
Cohesion: 0.13
Nodes (7): StaysView, SelectedLine, CustomerDialog, Chosen, SiteDialog, Chosen, Ui

### Community 44 - "Theory"
Cohesion: 0.13
Nodes (4): LinkNotices, ItemText, ItemTextTests, LinkNoticesTests

### Community 45 - "Program.Main"
Cohesion: 0.14
Nodes (9): Program, Lang, Culture, English, WorkView, DoorView, DeliveriesView, OccupiedView (+1 more)

### Community 46 - "RefundCreditOffer"
Cohesion: 0.11
Nodes (5): RefundCreditOffer, Credits, RefundCreditTests, English, French

### Community 47 - "ShiftCloseDialog"
Cohesion: 0.14
Nodes (3): ShiftCloseDialog, ClosingThisPost, ShiftCloseCore

### Community 48 - "ProcessPaymentRequest"
Cohesion: 0.16
Nodes (7): OnlineBooking, Held, ClosingKey, OneAtATime, Payment, Sold, SimpleOnlineBookingTests

### Community 49 - "CustomerCardOffer"
Cohesion: 0.15
Nodes (4): CardSale, CardSalesPanel, CustomerCardOffer, CardSaleTests

### Community 50 - "PosContext"
Cohesion: 0.11
Nodes (15): CustomerPickerDialog, DateDialog, UnsettledDialog, Decision, Leave, None, Pay, ItemDetails (+7 more)

### Community 52 - "GuestAccountTests.A_session_the_server_forgot_is_not_an_empty_accountAsync"
Cohesion: 0.19
Nodes (3): GuestAccount, GuestStay, GuestAccountTests

### Community 53 - "SiteContract"
Cohesion: 0.12
Nodes (7): SiteContract, Client, English, French, IsOpen, ShiftOpen, State

### Community 54 - "PostWindow"
Cohesion: 0.13
Nodes (7): LoginPanel, OpenShiftPanel, ElsewhereId, ResumableHere, PausedPanel, PostWindow, TextDialog

### Community 57 - "ChatPanel"
Cohesion: 0.13
Nodes (7): ChatPanel, Available, IsOpen, Online, Thinking, UnreadTotal, Usable

### Community 58 - "MissingExtension"
Cohesion: 0.18
Nodes (6): MissingExtension, CashRounding, None, NotReceived, RequiredExtensions, RequiredExtensionsTests

### Community 59 - "RefundDialog"
Cohesion: 0.14
Nodes (7): RefundDialog, English, Line, MethodCode, MoneyBack, Offer, Reason

### Community 60 - "Lang.T"
Cohesion: 0.17
Nodes (5): CloseShiftDialog, Camping simple, Lancer, Règles que suit cet exemple, Rules this example follows

### Community 62 - "Member"
Cohesion: 0.23
Nodes (3): MemberForm, MemberRequests, CustomerRecordTests

### Community 64 - "Nightclub"
Cohesion: 0.10
Nodes (18): Nightclub, Où regarder, `SimpleCamping.Core`, un fichier par sujet, Avant de pousser, Communiquer avec le serveur, Compiler et lancer, Documentation et agents IA, Développer (+10 more)

### Community 65 - "FakeLink"
Cohesion: 0.22
Nodes (3): FakeLink, Held, Open

### Community 67 - "Interaction"
Cohesion: 0.19
Nodes (3): InteractionChoiceDialog, ChoiceAnswer, InteractionChoiceCore

### Community 68 - "CampTabs"
Cohesion: 0.17
Nodes (14): CampTabs, BarSale, Context, Courts, Customers, Deliveries, Devices, Door (+6 more)

### Community 71 - "Account.razor"
Cohesion: 0.10
Nodes (19): BuyAsync, GoAsync, OnInitializedAsync, Opened, ProductOf, AntiforgeryToken, CampOptions, HeadContent (+11 more)

### Community 72 - "PosDialog"
Cohesion: 0.12
Nodes (12): PosDialog, Cart, Context, FirstField, FooterBar, Lang, Screen, DialogFooter (+4 more)

### Community 73 - "PosView"
Cohesion: 0.15
Nodes (6): PosView, Cart, Context, Lang, Screen, Shell

### Community 74 - "Components/_Imports.razor"
Cohesion: 0.11
Nodes (8): Microsoft.AspNetCore.Components.Forms, Microsoft.AspNetCore.Components.Routing, Microsoft.AspNetCore.Components.Web, System.Globalization, SecurityHeaders, StillDeep.Examples.Camping.Website.Components, StillDeep.Examples.Camping.Website.Components.Layout, StillDeep.Examples.Camping.Website.Site.Words

### Community 76 - "MainShell"
Cohesion: 0.14
Nodes (9): MainShell, Cart, History, Lang, OpensInvoices, Sale, Screen, ShowsSale (+1 more)

### Community 77 - "SessionAccess.CanView"
Cohesion: 0.17
Nodes (6): PosTab, SessionAccess, CanPickCustomer, WorkTab, SessionAccessTests, UndeclaredView

### Community 78 - "Product"
Cohesion: 0.23
Nodes (5): SaleShowcase, SaleTile, Chosen, Product, SaleShowcaseTests

### Community 79 - "CustomersView.SelectPurchaseAsync"
Cohesion: 0.11
Nodes (8): CustomerTab, Account, Files, History, Stays, PastTab, Purchases, Reservations

### Community 81 - "RefundOfferWatch"
Cohesion: 0.12
Nodes (14): RefundTerms, Asked, Known, Refused, Unknown, RefundOfferWatch, Answered, Credits (+6 more)

### Community 84 - "StillDeep.Examples.Camping.slnx"
Cohesion: 0.15
Nodes (16): SimpleCamping.FrontDesk, net11.0-windows, Microsoft.NET.Sdk, SimpleCamping.Forms, net11.0-windows, StillDeep.Pos.Devices.Windows, Microsoft.NET.Sdk, SimpleCamping.Nightclub (+8 more)

### Community 86 - "ReaderRow"
Cohesion: 0.12
Nodes (13): Choice, ReaderRow, BaudRate, BaudRates, IsSerial, Kind, Kinds, Label (+5 more)

### Community 87 - "PrinterRow"
Cohesion: 0.13
Nodes (15): PrinterRow, EffectiveEndpoint, Endpoint, HasChanged, Label, Mode, Modes, Paper (+7 more)

### Community 88 - "Components/Pages/Home.razor"
Cohesion: 0.12
Nodes (15): Css, FreeText, HasNights, HrefOf, Num, OnInitializedAsync, CampOptions, DatesForm (+7 more)

### Community 89 - "StillDeep Camping"
Cohesion: 0.12
Nodes (16): Before you push, Build and run, Command line, Develop, Documentation and AI agents, License, Make it yours, Network (+8 more)

### Community 90 - "AGENTS.md"
Cohesion: 0.13
Nodes (14): 1. Know the business before writing code, 2. Build only what StillDeep does, 3. One post per workplace, with its own screens, 4. Design it, then look at it, 5. What the demo gives, and what it does not, 6. Before saying it is done, Build and test, Building software for a business (+6 more)

### Community 92 - "ReservationCancel"
Cohesion: 0.24
Nodes (6): ReservationCancel, Ask, IdempotencyKey, Preview, ReservationCancelDialog, Reason

### Community 95 - "SignIn.razor"
Cohesion: 0.14
Nodes (10): AntiforgeryToken, CampOptions, SignOutAsync, AntiforgeryToken, CampOptions, HeadContent, PageTitle, SignInAsync (+2 more)

### Community 97 - "ChatPanel.RenderConversation"
Cohesion: 0.21
Nodes (6): Bubble, HasText, HasTime, Reports, ProductRow, ReportRow

### Community 98 - "ChatPanel.Render"
Cohesion: 0.20
Nodes (3): ContactRow, HasUnread, Unread

### Community 99 - "ChatText"
Cohesion: 0.30
Nodes (4): ChatText, Rich, Source, StyleKeyOverride

### Community 100 - "Lang.TryRead"
Cohesion: 0.21
Nodes (4): ItemOptionsDialog, Details, TenderDialog, Tender

### Community 101 - "GateCard"
Cohesion: 0.14
Nodes (5): FillWrapPanel, MinItemWidth, GateCard, Subtitle, Title

### Community 102 - "IOptions"
Cohesion: 0.14
Nodes (10): CampOptions, CampOptions, HeadContent, PageTitle, CampOptions, PageTitle, HeadOutlet, route:/erreur (+2 more)

### Community 103 - "OrderPage.razor"
Cohesion: 0.14
Nodes (13): CancelAsync, ConfirmAsync, DoneAsync, OnInitializedAsync, PayAsync, PayWithCampCardAsync, AntiforgeryToken, CampOptions (+5 more)

### Community 104 - "CampMark"
Cohesion: 0.17
Nodes (3): CampMark, Logo, Size

### Community 106 - "Delivery.razor"
Cohesion: 0.15
Nodes (12): OnInitializedAsync, OrderAsync, AntiforgeryToken, CampOptions, Grpc.Core, PageTitle, SearchAsync, Shown (+4 more)

### Community 107 - "Facilities.razor"
Cohesion: 0.15
Nodes (12): BookAsync, HourText, OnInitializedAsync, PriceText, AntiforgeryToken, CampOptions, PageTitle, StillDeep.Intelligence.Client.ContractIds (+4 more)

### Community 108 - "SitePage.razor"
Cohesion: 0.15
Nodes (12): BookAsync, OnInitializedAsync, AntiforgeryToken, CampOptions, DatesForm, PageTitle, StillDeep.Intelligence.Client.ContractIds, StillDeep.Intelligence.Contracts.V1.StayBookingUnit (+4 more)

### Community 109 - "Book.razor"
Cohesion: 0.15
Nodes (10): HoldAsync, OnInitializedAsync, PayAsync, AntiforgeryToken, Iso, OnInitializedAsync, Party, route:/ (+2 more)

### Community 111 - "RefundDialog.TryPicks"
Cohesion: 0.21
Nodes (3): RefundPick, SaleUnits, RefundChoice

### Community 112 - "StillDeep.Examples.Camping.Tests.csproj"
Cohesion: 0.17
Nodes (10): net11.0, StillDeep.Intelligence.Client, Microsoft.NET.Sdk, Avalonia.Headless, net11.0, net11.0-windows, Microsoft.NET.Test.Sdk, xunit (+2 more)

### Community 115 - "ChatProductSearch.FindAsync"
Cohesion: 0.20
Nodes (3): ChatProductSearch, ChatProductsFound, None

### Community 116 - "Icon"
Cohesion: 0.20
Nodes (3): Icon, Kind, Size

### Community 118 - "Zone.razor"
Cohesion: 0.18
Nodes (10): Num, OnInitializedAsync, CampOptions, DatesForm, PageTitle, SiteState, StillDeep.Intelligence.Client.ContractIds, StillDeep.Intelligence.Contracts.V1.StayLocation (+2 more)

### Community 120 - "StillDeep.Examples.Camping.Common"
Cohesion: 0.20
Nodes (9): StillDeep.Examples.Camping.Common, net11.0, StillDeep.Intelligence.Client, Microsoft.NET.Sdk, net11.0, StillDeep.Intelligence.Client, StillDeep.Pos.Lib, Microsoft.NET.Sdk.Web (+1 more)

### Community 121 - "RefundDraft"
Cohesion: 0.22
Nodes (6): RefundDraft, Ask, IdempotencyKey, Lines, Options, Sale

### Community 124 - "StillDeep.Examples.Camping.Shell.csproj"
Cohesion: 0.20
Nodes (9): net11.0, net11.0-windows, Avalonia.Desktop, StillDeep.Intelligence.Client, StillDeep.Pos.Devices.Windows, StillDeep.Pos.Lib, Microsoft.NET.Sdk, Avalonia (+1 more)

### Community 125 - "MediaImage"
Cohesion: 0.24
Nodes (5): MediaImage, Client, HasImage, StyleKeyOverride, Url

### Community 127 - "Guide.razor"
Cohesion: 0.20
Nodes (8): MySiteLabel, Num, OnInitializedAsync, CampOptions, GuidePoint, HeadContent, PageTitle, route:/guide

### Community 128 - "StayDates"
Cohesion: 0.29
Nodes (5): StayDates, Nights, Problem, Query, Window

### Community 130 - "README.md"
Cohesion: 0.31
Nodes (4): Run, Simple Camping, `SimpleCamping.Core`, one file per topic, Where to look

### Community 134 - "Bookings"
Cohesion: 0.25
Nodes (6): OnInitialized, CampOptions, HeadContent, OrderSummary, PageTitle, route:/merci/{Token:guid}

### Community 138 - "SimpleCamping.Core.csproj"
Cohesion: 0.25
Nodes (7): net11.0, StillDeep.Intelligence.Client, StillDeep.Pos.Lib, Microsoft.NET.Sdk, SimpleCamping.Website, net11.0, Microsoft.NET.Sdk.Web

### Community 144 - "TableHead"
Cohesion: 0.29
Nodes (4): TableHead, Columns, RightColumns, StyleKeyOverride

### Community 147 - "TestCard"
Cohesion: 0.33
Nodes (3): TestCard, Digits, LastFour

### Community 150 - "Website/_Imports.razor"
Cohesion: 0.33
Nodes (5): Grpc.Core, Microsoft.AspNetCore.Components.Forms, Microsoft.AspNetCore.Components.Routing, Microsoft.AspNetCore.Components.Web, System.Globalization

### Community 151 - "StillDeep.Examples.Camping.Website.Tests.csproj"
Cohesion: 0.33
Nodes (5): net11.0, Microsoft.NET.Test.Sdk, xunit, xunit.runner.visualstudio, Microsoft.NET.Sdk

### Community 152 - "StillDeep.Examples.Camping.FrontDesk.csproj"
Cohesion: 0.40
Nodes (4): net11.0, net11.0-windows, Avalonia.Desktop, Microsoft.NET.Sdk

### Community 153 - "CardSaleProblem"
Cohesion: 0.40
Nodes (5): CardSaleProblem, NeedsCustomer, None, NotAllowed, NotForSale

### Community 154 - "StillDeep.Examples.Camping.Nightclub.csproj"
Cohesion: 0.40
Nodes (4): net11.0, net11.0-windows, Avalonia.Desktop, Microsoft.NET.Sdk

### Community 155 - "StillDeep.Examples.Camping.Staff.csproj"
Cohesion: 0.40
Nodes (4): net11.0, net11.0-windows, Avalonia.Desktop, Microsoft.NET.Sdk

### Community 156 - "StillDeep.Examples.Camping.Store.csproj"
Cohesion: 0.40
Nodes (4): net11.0, net11.0-windows, Avalonia.Desktop, Microsoft.NET.Sdk

### Community 157 - "guide.js"
Cohesion: 0.70
Nodes (4): center(), draw(), manual(), t()

### Community 159 - "Routes.razor"
Cohesion: 0.50
Nodes (3): Found, Router, RouteView

### Community 160 - "Pages/App.razor"
Cohesion: 0.50
Nodes (3): Found, Router, RouteView

## Knowledge Gaps
- **490 isolated node(s):** `Design`, `net11.0`, `net11.0-windows`, `Avalonia.Desktop`, `Microsoft.NET.Sdk` (+485 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 813 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **61 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StillDeep.Intelligence.Contracts.V1` connect `StillDeep.Intelligence.Contracts.V1` to `StillDeep.Intelligence.Client`, `StillDeep.Examples.Camping.Screen`, `stilldeep_shared_access`, `SiteLanguage`, `StillDeep.Examples.Camping.Shell.Ui`, `CampApp.cs`, `Website/_Imports.razor`?**
  _High betweenness centrality (0.044) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `SaleView` (e.g. with `BarSale` and `Store`) actually correct?**
  _`SaleView` has 2 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Design`, `net11.0`, `net11.0-windows` to the rest of the system?**
  _490 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `PostScreen` be split into smaller, more focused modules?**
  _Cohesion score 0.04847937368262571 - nodes in this community are weakly interconnected._
- **Why does `MainShell` connect `MainShell` to `PostScreen`, `StillDeep.Examples.Camping.Screen`, `Task`, `SaleCart`, `Lang`, `IReadOnlyList`, `CustomersView`, `SaleView`, `Campground.Open`, `Stay`, `CampScreensTests`, `SessionState`, `HistoryView`, `PosDialog.L`, `CustomerCardOffer`, `PosContext`, `CourtsView`, `ChatPanel`, `PosView`, `CampApp`, `SessionAccess.CanView`, `MainShell.MainShell`, `ChatPanel.Render`, `Window`, `PosView.Dispose`, `Icon`, `MainShell.Render`, `MainShell.OfferDuplicateAsync`, `MainShell.OnNoticeAsync`?**
  _High betweenness centrality (0.039) - this node is a cross-community bridge._
- **Are the 5 inferred relationships involving `PostScreen` (e.g. with `What this repository is` and `Communiquer avec le serveur`) actually correct?**
  _`PostScreen` has 5 INFERRED edges - model-reasoned connections that need verification._
- **Should `StillDeep.Intelligence.Client` be split into smaller, more focused modules?**
  _Cohesion score 0.05907172995780591 - nodes in this community are weakly interconnected._