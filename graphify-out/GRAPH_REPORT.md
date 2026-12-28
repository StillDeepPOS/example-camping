# Graph Report - pub-camping  (2026-12-27)

## Corpus Check
- 285 files · ~160,335 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 79 file(s) not represented in the graph (top: .axaml 47, .nupkg 16, (none) 4)
- WARNING: 79 of 371 files seen (21%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 3595 nodes · 11367 edges · 165 communities (108 shown, 57 thin omitted)
- Extraction: 90% EXTRACTED · 10% INFERRED · 0% AMBIGUOUS · INFERRED: 1085 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- StillDeep.Intelligence.Contracts.V1
- system_globalization
- CancellationToken
- StillDeep.Examples.Camping.Shell.Views
- PostScreen
- Fact
- SaleView
- DevicesView
- SitePlan
- Task
- CustomersView
- stilldeep_shared_access
- SaleCartTests.OpenAsync
- IReadOnlyList
- SaleCart
- PaymentView
- StillDeepPost
- CampPost
- Sale
- CustomerFilesTab
- Ui.RunAsync
- FakeLink
- Campground.Open
- HistoryView
- AccountPanel
- BookingsTests.Site
- Button
- FakeLink
- StillDeepPost.StillDeepPost
- CustomerCardOffer
- Stay
- HistoryTests
- SaleView.OnScannedAsync
- SiteStaysTests.Sites_show_their_state_and_the_price_the_engine_quotesAsync
- Order
- SiteLanguage
- check-extra.py
- PostDesign
- SessionState
- Lang.T
- CultureInfo
- DiscountDialog
- CampGuide
- PosDialog.L
- SaleReceipt
- Lang
- StayLocation
- Theory
- Member
- PosContext
- ShiftCloseDialog
- MainShell
- CampTabs
- CampMark
- PostWindow
- SiteContract
- PosDialog
- OrderCart
- StaysView
- CampApp.cs
- ChatPanel
- MainShell.Notify
- RefundDialog
- ShiftOpenView
- ChatText
- LoginView
- CampApp
- Account.razor
- TileArt
- RefundCreditOffer
- RefundDialog.PreviewAsync
- Interaction
- Employees
- ReservationCancel
- Product
- RefundOfferWatch
- Lang.L
- DoorView
- SessionAccess.CanView
- BookingView
- StillDeep.Examples.Camping.slnx
- StillDeep Camping
- ChatCore
- CartLine
- CourtsView
- Components/Pages/Home.razor
- Availability.NightsAsync
- StillDeep Camping
- AGENTS.md
- ChatPanel.Render
- SignIn.razor
- ChatPanel.RenderConversation
- IOptions
- OrderPage.razor
- Window
- Delivery.razor
- Facilities.razor
- SitePage.razor
- CampPost.StopAsync
- Book.razor
- StillDeep.Examples.Camping.Tests.csproj
- HeldCartsDialog
- ShiftPickerDialog.LoadAsync
- CustomersCore
- PauseView
- HostLinkState
- ChatProductSearch.FindAsync
- CustomerFiles.ReadAsync
- RefundCreditTests
- RefundDraft
- RefundDialog.TryPicks
- MissingExtension
- RefreshingView
- Event
- Zone.razor
- CampOptions
- CloseShiftDialog
- SiteDialog
- MediaImage
- StillDeep.Examples.Camping.Common
- MainShell.MainShell
- PosView
- StillDeep.Examples.Camping.Shell.csproj
- Guide.razor
- README.md
- GuidePosition.PlaceAsync
- Bookings
- SimpleCamping.Core.csproj
- ThemeStore
- DesktopLanguageTests.cs
- StaticIntegrity
- TestCard
- ChatPeer
- SaleWords.Printed
- GateCard
- CampHealthCheck
- Website/_Imports.razor
- DemoIdentityLoadTests
- StillDeep.Examples.Camping.Website.Tests.csproj
- StillDeep.Examples.Camping.FrontDesk.csproj
- CustomerChoice
- ItemOptionsDialog
- CustomerTab
- StillDeep.Examples.Camping.Nightclub.csproj
- StillDeep.Examples.Camping.Staff.csproj
- StillDeep.Examples.Camping.Store.csproj
- guide.js
- Routes.razor
- Pages/App.razor
- ExampleExtensions.cs
- ReservationRow
- .mcp.json
- run.sh

## God Nodes (most connected - your core abstractions)
1. `StillDeep.Intelligence.Contracts.V1` - 140 edges
2. `SaleView` - 138 edges
3. `PostScreen` - 122 edges
4. `MainShell` - 87 edges
5. `CustomersView` - 83 edges
6. `StillDeep.Examples.Camping.Screen` - 78 edges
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

## Communities (165 total, 57 thin omitted)

### Community 0 - "StillDeep.Intelligence.Contracts.V1"
Cohesion: 0.07
Nodes (7): StillDeep.Examples.Camping.Shell.Chat, StillDeep.Examples.Camping.Tests, StillDeep.Examples.Camping.Screen, StillDeep.Examples.Camping.Shell, Google.Protobuf.WellKnownTypes.Timestamp, StillDeep.Intelligence.Client, StillDeep.Intelligence.Contracts.V1

### Community 1 - "system_globalization"
Cohesion: 0.04
Nodes (12): Microsoft.AspNetCore.Components.Forms, Microsoft.AspNetCore.Components.Routing, Microsoft.AspNetCore.Components.Web, System.Globalization, SecurityHeaders, StillDeep.Examples.Camping.Website.Tests, StillDeep.Examples.Camping.Website.Site, StillDeep.Examples.Camping.Website.Components (+4 more)

### Community 2 - "CancellationToken"
Cohesion: 0.10
Nodes (15): Bookings, LoopLogger, SiteRefusal, Code, DeliveryCatalog, OrderOutcome, Shown, GuestSession (+7 more)

### Community 3 - "StillDeep.Examples.Camping.Shell.Views"
Cohesion: 0.08
Nodes (4): StillDeep.Examples.Camping.Shell.Ui, StillDeep.Examples.Camping.Shell.Views, PosDialogTests, QuantityDialogTests

### Community 4 - "PostScreen"
Cohesion: 0.06
Nodes (19): PostScreen, BadgeWait, Chat, Client, Clock, DisplayLocale, Events, Format (+11 more)

### Community 5 - "Fact"
Cohesion: 0.08
Nodes (12): PostScreenOptions, Context, Culture, Deliver, DisplayLocale, Fault, PostLabel, StoreName (+4 more)

### Community 6 - "SaleView"
Cohesion: 0.08
Nodes (4): TaxNames, SaleView, Current, SelectedLine

### Community 7 - "DevicesView"
Cohesion: 0.05
Nodes (30): Choice, DevicesView, PrinterRow, EffectiveEndpoint, Endpoint, HasChanged, Label, Mode (+22 more)

### Community 8 - "SitePlan"
Cohesion: 0.08
Nodes (15): MapBox, MapDrawing, MapFit, MapPoint, PlanSite, PlanZone, SiteFacts, SitePlan (+7 more)

### Community 9 - "Task"
Cohesion: 0.08
Nodes (3): SaleRepriced, PaymentCore, SaleCore

### Community 10 - "CustomersView"
Cohesion: 0.07
Nodes (12): Customers, CustomersView, OpensInvoices, PastTab, Purchases, Reservations, PickMode, SelectedId (+4 more)

### Community 11 - "stilldeep_shared_access"
Cohesion: 0.07
Nodes (11): SimpleCamping.Nightclub, SimpleCamping.Staff, StillDeep.Examples.Camping.Shell.Dialogs, SimpleCamping.FrontDesk, SimpleCamping.Store, SimpleCamping.Forms, SimpleCamping.Core, Program (+3 more)

### Community 12 - "SaleCartTests.OpenAsync"
Cohesion: 0.13
Nodes (3): OnlineBooking, SaleCartTests, SimpleOnlineBookingTests

### Community 13 - "IReadOnlyList"
Cohesion: 0.08
Nodes (9): CampDeliveries, CampDelivery, CampItems, PostDays, StaysCore, Today, Delivery, SiteSquare (+1 more)

### Community 14 - "SaleCart"
Cohesion: 0.08
Nodes (13): SaleCart, Ask, AutoFinalize, CartId, Current, HasCart, HasLines, InPayment (+5 more)

### Community 15 - "PaymentView"
Cohesion: 0.11
Nodes (6): CampPayments, PaymentView, Active, Current, LineArt, Visible

### Community 16 - "StillDeepPost"
Cohesion: 0.06
Nodes (20): StillDeepPost, Catalog, Client, Customers, Deliveries, Employees, Format, Local (+12 more)

### Community 17 - "CampPost"
Cohesion: 0.08
Nodes (8): CampPost, Contract, IsLinked, IsOpen, LoopLogger, ShiftOpen, Guests, GuidePosition

### Community 18 - "Sale"
Cohesion: 0.09
Nodes (5): Sale, Ask, Current, InPayment, LastSale

### Community 19 - "CustomerFilesTab"
Cohesion: 0.09
Nodes (8): ListOrder, Names, CustomerFilesTab, CanAdd, MaxUploadBytes, Selected, FileRow, CustomerFilesCore

### Community 21 - "FakeLink"
Cohesion: 0.12
Nodes (6): GuestAccount, GuestStay, FakeLink, Held, Open, GuestAccountTests

### Community 23 - "HistoryView"
Cohesion: 0.10
Nodes (10): History, HistoryView, InvoiceLine, InvoiceRow, HistoryCore, Held, ClosingKey, OneAtATime (+2 more)

### Community 24 - "AccountPanel"
Cohesion: 0.11
Nodes (6): TableHead, Columns, RightColumns, StyleKeyOverride, AccountPanel, AccountCore

### Community 27 - "FakeLink"
Cohesion: 0.09
Nodes (9): FakeLink, Events, Headers, Open, Requests, Stream, Current, Reader (+1 more)

### Community 28 - "StillDeepPost.StillDeepPost"
Cohesion: 0.07
Nodes (11): Catalog, Customers, Deliveries, Nightclub, ShiftDesk, CanResumeHere, Current, Elsewhere (+3 more)

### Community 29 - "CustomerCardOffer"
Cohesion: 0.10
Nodes (9): CardSale, CardSaleProblem, NeedsCustomer, None, NotAllowed, NotForSale, CardSalesPanel, CustomerCardOffer (+1 more)

### Community 30 - "Stay"
Cohesion: 0.14
Nodes (6): StayText, StayRow, CustomerHistory, StayGestures, Lang, StaysView

### Community 31 - "HistoryTests"
Cohesion: 0.16
Nodes (3): InvoiceSearch, InvoiceSearchResult, HistoryTests

### Community 34 - "Order"
Cohesion: 0.06
Nodes (32): Order, Discount, FinishedAt, Gate, HeldUntil, InvoiceIds, InvoiceNumbers, Kind (+24 more)

### Community 35 - "SiteLanguage"
Cohesion: 0.09
Nodes (7): SiteLanguage, Code, Current, IsEnglish, Tag, Words, SiteLanguageTests

### Community 36 - "check-extra.py"
Cohesion: 0.13
Nodes (14): main(), run(), git(), main(), mask(), outgoing(), private_values(), commit_problems() (+6 more)

### Community 37 - "PostDesign"
Cohesion: 0.07
Nodes (21): Program, Design, PostDesign, DefaultTheme, Handheld, Header, Logo, LogoSaysName (+13 more)

### Community 38 - "SessionState"
Cohesion: 0.19
Nodes (3): PostChat, WholeCustomerFile, ChatTests

### Community 39 - "Lang.T"
Cohesion: 0.16
Nodes (6): Lang, Culture, English, CatalogView, WorkView, DeliveriesView

### Community 40 - "CultureInfo"
Cohesion: 0.14
Nodes (5): CustomerText, ScreenCulture, Zones, SiteRates, SitePlanTests

### Community 41 - "DiscountDialog"
Cohesion: 0.13
Nodes (8): DiscountEntry, Cents, Percent, PercentMillionths, DiscountDialog, Choice, ReasonMissing, ReasonText

### Community 42 - "CampGuide"
Cohesion: 0.12
Nodes (8): CampGuide, Places, Projection, Sites, GuideFix, GuidePoint, Spot, GuestGuide

### Community 43 - "PosDialog.L"
Cohesion: 0.15
Nodes (6): FileEditDialog, LocationPickerDialog, Choice, QuantityDialog, TextPromptDialog, TipDialog

### Community 45 - "Lang"
Cohesion: 0.10
Nodes (8): Lang, Culture, IsEnglish, Names, StatusText, Headless, NightclubHeadless, DesktopLanguageTests

### Community 47 - "Theory"
Cohesion: 0.14
Nodes (4): LinkNotices, ItemText, ItemTextTests, LinkNoticesTests

### Community 48 - "Member"
Cohesion: 0.18
Nodes (4): MemberForm, MemberRequests, CustomerEditDialog, CustomerRecordTests

### Community 49 - "PosContext"
Cohesion: 0.10
Nodes (15): CustomerPickerDialog, DateDialog, UnsettledDialog, Decision, Leave, None, Pay, ItemDetails (+7 more)

### Community 50 - "ShiftCloseDialog"
Cohesion: 0.15
Nodes (3): ShiftCloseDialog, ClosingThisPost, ShiftCloseCore

### Community 51 - "MainShell"
Cohesion: 0.13
Nodes (7): MainShell, Cart, Lang, Sale, Screen, ShowsSale, ShellBench

### Community 52 - "CampTabs"
Cohesion: 0.13
Nodes (14): CampTabs, BarSale, Context, Courts, Customers, Deliveries, Devices, Door (+6 more)

### Community 53 - "CampMark"
Cohesion: 0.10
Nodes (8): CampMark, Logo, Size, FillWrapPanel, MinItemWidth, Icon, Kind, Size

### Community 54 - "PostWindow"
Cohesion: 0.13
Nodes (7): LoginPanel, OpenShiftPanel, ElsewhereId, ResumableHere, PausedPanel, PostWindow, TextDialog

### Community 55 - "SiteContract"
Cohesion: 0.13
Nodes (7): SiteContract, Client, English, French, IsOpen, ShiftOpen, State

### Community 56 - "PosDialog"
Cohesion: 0.11
Nodes (14): PosDialog, Cart, Context, FirstField, FooterBar, Lang, Screen, TenderDialog (+6 more)

### Community 57 - "OrderCart"
Cohesion: 0.14
Nodes (12): OrderCart, Cart, CartId, FinalizeKey, GuestToken, Labels, Payment, Tipped (+4 more)

### Community 58 - "StaysView"
Cohesion: 0.16
Nodes (5): StaysView, SelectedLine, CustomerDialog, Chosen, Ui

### Community 60 - "ChatPanel"
Cohesion: 0.13
Nodes (7): ChatPanel, Available, IsOpen, Online, Thinking, UnreadTotal, Usable

### Community 62 - "RefundDialog"
Cohesion: 0.14
Nodes (7): RefundDialog, English, Line, MethodCode, MoneyBack, Offer, Reason

### Community 64 - "ChatText"
Cohesion: 0.21
Nodes (5): ChatText, Rich, Source, StyleKeyOverride, SiteThemeTests

### Community 67 - "Account.razor"
Cohesion: 0.10
Nodes (19): BuyAsync, GoAsync, OnInitializedAsync, Opened, ProductOf, AntiforgeryToken, CampOptions, HeadContent (+11 more)

### Community 71 - "Interaction"
Cohesion: 0.20
Nodes (3): InteractionChoiceDialog, ChoiceAnswer, InteractionChoiceCore

### Community 72 - "Employees"
Cohesion: 0.12
Nodes (9): Employees, DemoPassword, SignedIn, Camping simple, Lancer, Où regarder, Règles que suit cet exemple, `SimpleCamping.Core`, un fichier par sujet (+1 more)

### Community 73 - "ReservationCancel"
Cohesion: 0.22
Nodes (6): ReservationCancel, Ask, IdempotencyKey, Preview, ReservationCancelDialog, Reason

### Community 74 - "Product"
Cohesion: 0.23
Nodes (5): SaleShowcase, SaleTile, Chosen, Product, SaleShowcaseTests

### Community 75 - "RefundOfferWatch"
Cohesion: 0.12
Nodes (14): RefundTerms, Asked, Known, Refused, Unknown, RefundOfferWatch, Answered, Credits (+6 more)

### Community 77 - "DoorView"
Cohesion: 0.19
Nodes (3): DoorView, DoorCore, Sale

### Community 78 - "SessionAccess.CanView"
Cohesion: 0.18
Nodes (6): OpensInvoices, SessionAccess, CanPickCustomer, WorkTab, SessionAccessTests, UndeclaredView

### Community 80 - "StillDeep.Examples.Camping.slnx"
Cohesion: 0.15
Nodes (16): SimpleCamping.FrontDesk, net11.0-windows, Microsoft.NET.Sdk, SimpleCamping.Forms, net11.0-windows, StillDeep.Pos.Devices.Windows, Microsoft.NET.Sdk, SimpleCamping.Nightclub (+8 more)

### Community 81 - "StillDeep Camping"
Cohesion: 0.12
Nodes (17): Before you push, Build and run, Command line, Develop, Documentation and AI agents, From a fresh Ubuntu 26.04, License, Make it yours (+9 more)

### Community 85 - "Components/Pages/Home.razor"
Cohesion: 0.12
Nodes (15): Css, FreeText, HasNights, HrefOf, Num, OnInitializedAsync, CampOptions, DatesForm (+7 more)

### Community 86 - "Availability.NightsAsync"
Cohesion: 0.20
Nodes (7): Availability, SiteState, StayDates, Nights, Problem, Query, Window

### Community 87 - "StillDeep Camping"
Cohesion: 0.12
Nodes (16): Avant de pousser, Communiquer avec le serveur, Compiler et lancer, Documentation et agents IA, Développer, En ligne de commande, En un clic, Exemples simples (+8 more)

### Community 88 - "AGENTS.md"
Cohesion: 0.13
Nodes (14): 1. Know the business before writing code, 2. Build only what StillDeep does, 3. One post per workplace, with its own screens, 4. Design it, then look at it, 5. What the demo gives, and what it does not, 6. Before saying it is done, Build and test, Building software for a business (+6 more)

### Community 90 - "ChatPanel.Render"
Cohesion: 0.17
Nodes (3): ContactRow, HasUnread, Unread

### Community 91 - "SignIn.razor"
Cohesion: 0.14
Nodes (10): AntiforgeryToken, CampOptions, SignOutAsync, AntiforgeryToken, CampOptions, HeadContent, PageTitle, SignInAsync (+2 more)

### Community 92 - "ChatPanel.RenderConversation"
Cohesion: 0.21
Nodes (6): Bubble, HasText, HasTime, Reports, ProductRow, ReportRow

### Community 93 - "IOptions"
Cohesion: 0.14
Nodes (10): CampOptions, CampOptions, HeadContent, PageTitle, CampOptions, PageTitle, HeadOutlet, route:/erreur (+2 more)

### Community 94 - "OrderPage.razor"
Cohesion: 0.14
Nodes (13): CancelAsync, ConfirmAsync, DoneAsync, OnInitializedAsync, PayAsync, PayWithCampCardAsync, AntiforgeryToken, CampOptions (+5 more)

### Community 96 - "Delivery.razor"
Cohesion: 0.15
Nodes (12): OnInitializedAsync, OrderAsync, AntiforgeryToken, CampOptions, Grpc.Core, PageTitle, SearchAsync, Shown (+4 more)

### Community 97 - "Facilities.razor"
Cohesion: 0.15
Nodes (12): BookAsync, HourText, OnInitializedAsync, PriceText, AntiforgeryToken, CampOptions, PageTitle, StillDeep.Intelligence.Client.ContractIds (+4 more)

### Community 98 - "SitePage.razor"
Cohesion: 0.15
Nodes (12): BookAsync, OnInitializedAsync, AntiforgeryToken, CampOptions, DatesForm, PageTitle, StillDeep.Intelligence.Client.ContractIds, StillDeep.Intelligence.Contracts.V1.StayBookingUnit (+4 more)

### Community 100 - "Book.razor"
Cohesion: 0.15
Nodes (10): HoldAsync, OnInitializedAsync, PayAsync, AntiforgeryToken, Iso, OnInitializedAsync, Party, route:/ (+2 more)

### Community 101 - "StillDeep.Examples.Camping.Tests.csproj"
Cohesion: 0.17
Nodes (10): net11.0, StillDeep.Intelligence.Client, Microsoft.NET.Sdk, Avalonia.Headless, net11.0, net11.0-windows, Microsoft.NET.Test.Sdk, xunit (+2 more)

### Community 102 - "HeldCartsDialog"
Cohesion: 0.27
Nodes (3): HeldCartsDialog, SplitDialog, Split

### Community 106 - "HostLinkState"
Cohesion: 0.25
Nodes (3): LinkWords, LinkWords, IsLinked

### Community 107 - "ChatProductSearch.FindAsync"
Cohesion: 0.20
Nodes (3): ChatProductSearch, ChatProductsFound, None

### Community 109 - "RefundCreditTests"
Cohesion: 0.24
Nodes (3): RefundCreditTests, English, French

### Community 110 - "RefundDraft"
Cohesion: 0.22
Nodes (6): RefundDraft, Ask, IdempotencyKey, Lines, Options, Sale

### Community 111 - "RefundDialog.TryPicks"
Cohesion: 0.24
Nodes (3): RefundPick, SaleUnits, RefundChoice

### Community 112 - "MissingExtension"
Cohesion: 0.25
Nodes (5): MissingExtension, CashRounding, None, NotReceived, RequiredExtensions

### Community 115 - "Zone.razor"
Cohesion: 0.18
Nodes (10): Num, OnInitializedAsync, CampOptions, DatesForm, PageTitle, SiteState, StillDeep.Intelligence.Client.ContractIds, StillDeep.Intelligence.Contracts.V1.StayLocation (+2 more)

### Community 116 - "CampOptions"
Cohesion: 0.18
Nodes (10): CampOptions, HoldMinutes, Name, PathBase, PaymentMethodCode, PostId, ServerAddress, ServerCertificateSha512 (+2 more)

### Community 118 - "SiteDialog"
Cohesion: 0.27
Nodes (3): SiteDialog, Chosen, OccupiedView

### Community 119 - "MediaImage"
Cohesion: 0.20
Nodes (5): MediaImage, Client, HasImage, StyleKeyOverride, Url

### Community 120 - "StillDeep.Examples.Camping.Common"
Cohesion: 0.20
Nodes (9): StillDeep.Examples.Camping.Common, net11.0, StillDeep.Intelligence.Client, Microsoft.NET.Sdk, net11.0, StillDeep.Intelligence.Client, StillDeep.Pos.Lib, Microsoft.NET.Sdk.Web (+1 more)

### Community 122 - "PosView"
Cohesion: 0.20
Nodes (7): PosTab, PosView, Cart, Context, Lang, Screen, Shell

### Community 123 - "StillDeep.Examples.Camping.Shell.csproj"
Cohesion: 0.20
Nodes (9): net11.0, net11.0-windows, Avalonia.Desktop, StillDeep.Intelligence.Client, StillDeep.Pos.Devices.Windows, StillDeep.Pos.Lib, Microsoft.NET.Sdk, Avalonia (+1 more)

### Community 124 - "Guide.razor"
Cohesion: 0.20
Nodes (8): MySiteLabel, Num, OnInitializedAsync, CampOptions, GuidePoint, HeadContent, PageTitle, route:/guide

### Community 125 - "README.md"
Cohesion: 0.31
Nodes (4): Run, Simple Camping, `SimpleCamping.Core`, one file per topic, Where to look

### Community 128 - "Bookings"
Cohesion: 0.25
Nodes (6): OnInitialized, CampOptions, HeadContent, OrderSummary, PageTitle, route:/merci/{Token:guid}

### Community 131 - "SimpleCamping.Core.csproj"
Cohesion: 0.25
Nodes (7): net11.0, StillDeep.Intelligence.Client, StillDeep.Pos.Lib, Microsoft.NET.Sdk, SimpleCamping.Website, net11.0, Microsoft.NET.Sdk.Web

### Community 135 - "TestCard"
Cohesion: 0.33
Nodes (3): TestCard, Digits, LastFour

### Community 138 - "GateCard"
Cohesion: 0.33
Nodes (3): GateCard, Subtitle, Title

### Community 141 - "Website/_Imports.razor"
Cohesion: 0.33
Nodes (5): Grpc.Core, Microsoft.AspNetCore.Components.Forms, Microsoft.AspNetCore.Components.Routing, Microsoft.AspNetCore.Components.Web, System.Globalization

### Community 143 - "StillDeep.Examples.Camping.Website.Tests.csproj"
Cohesion: 0.33
Nodes (5): net11.0, Microsoft.NET.Test.Sdk, xunit, xunit.runner.visualstudio, Microsoft.NET.Sdk

### Community 144 - "StillDeep.Examples.Camping.FrontDesk.csproj"
Cohesion: 0.40
Nodes (4): net11.0, net11.0-windows, Avalonia.Desktop, Microsoft.NET.Sdk

### Community 147 - "CustomerTab"
Cohesion: 0.40
Nodes (5): CustomerTab, Account, Files, History, Stays

### Community 148 - "StillDeep.Examples.Camping.Nightclub.csproj"
Cohesion: 0.40
Nodes (4): net11.0, net11.0-windows, Avalonia.Desktop, Microsoft.NET.Sdk

### Community 149 - "StillDeep.Examples.Camping.Staff.csproj"
Cohesion: 0.40
Nodes (4): net11.0, net11.0-windows, Avalonia.Desktop, Microsoft.NET.Sdk

### Community 150 - "StillDeep.Examples.Camping.Store.csproj"
Cohesion: 0.40
Nodes (4): net11.0, net11.0-windows, Avalonia.Desktop, Microsoft.NET.Sdk

### Community 151 - "guide.js"
Cohesion: 0.70
Nodes (4): center(), draw(), manual(), t()

### Community 152 - "Routes.razor"
Cohesion: 0.50
Nodes (3): Found, Router, RouteView

### Community 153 - "Pages/App.razor"
Cohesion: 0.50
Nodes (3): Found, Router, RouteView

## Knowledge Gaps
- **490 isolated node(s):** `Design`, `net11.0`, `net11.0-windows`, `Avalonia.Desktop`, `Microsoft.NET.Sdk` (+485 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 814 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **57 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StillDeep.Intelligence.Contracts.V1` connect `StillDeep.Intelligence.Contracts.V1` to `system_globalization`, `StillDeep.Examples.Camping.Shell.Views`, `stilldeep_shared_access`, `StillDeepPost.StillDeepPost`, `CampApp.cs`, `DesktopLanguageTests.cs`, `Website/_Imports.razor`?**
  _High betweenness centrality (0.047) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `SaleView` (e.g. with `BarSale` and `Store`) actually correct?**
  _`SaleView` has 2 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Design`, `net11.0`, `net11.0-windows` to the rest of the system?**
  _490 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `StillDeep.Intelligence.Contracts.V1` be split into smaller, more focused modules?**
  _Cohesion score 0.06798623063683305 - nodes in this community are weakly interconnected._
- **Why does `SitePlan` connect `SitePlan` to `system_globalization`, `CancellationToken`, `IReadOnlyList`, `CustomerFilesTab`, `Campground.Open`, `CustomerCardOffer`, `SiteStaysTests.Sites_show_their_state_and_the_price_the_engine_quotesAsync`, `CultureInfo`, `CampGuide`, `StayLocation`, `CourtsView`, `IEnumerable`?**
  _High betweenness centrality (0.037) - this node is a cross-community bridge._
- **Are the 5 inferred relationships involving `PostScreen` (e.g. with `What this repository is` and `Communiquer avec le serveur`) actually correct?**
  _`PostScreen` has 5 INFERRED edges - model-reasoned connections that need verification._
- **Should `system_globalization` be split into smaller, more focused modules?**
  _Cohesion score 0.03827160493827161 - nodes in this community are weakly interconnected._