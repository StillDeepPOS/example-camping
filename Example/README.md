# Simple Camping

> [Version française](README.fr.md) · [Main README](../README.md)

The smallest readable example of the campground's five programs, in plain WinForms (standard controls, no styling, no
external component) and, for the website, three small pages. The point is not the screens: it is **how a screen talks to
StillDeep**. The full-featured programs of this repository are in `Camping/`.

## Where to look

| Project | What it holds |
|---|---|
| `Lib/Core` (`SimpleCamping.Core`) | **Every call to StillDeep, and nothing else.** No window, no WinForms reference. Start here. |
| `Lib/Forms` (`SimpleCamping.Forms`) | The windows shared by the four posts: sign in, open/close the shift, catalog, cart, payment, customer and site search, extension questions. Display only: they call `SimpleCamping.Core`, never the contract. |
| `FrontDesk` | Stays tab (arrivals, guests on site, departures, more nights) and New stay tab (grid of the sites: a click on a free one books it); a stay is paid in the cart beside them |
| `Store` | The camp store: catalog and cart, put on the account of a guest or of the site's occupant |
| `Nightclub` | Door tab (admission, camper's admission, coat check) and the bar |
| `Staff` | Deliveries of the day, guests on site, sale at the site |
| `Website` | Grid of the sites, sign-in, payment: three pages rendered on the server, no script, no database |

### `SimpleCamping.Core`, one file per topic

| File | Contract calls |
|---|---|
| `StillDeepPost.cs` | Starts the post in this process (`StillDeep.Pos.Lib`), opens the contract on its direct link, follows the session. |
| `Employees.cs` | `UserService.ListUsersForPost`, `SessionService.SignIn` / `SignOut` |
| `ShiftDesk.cs` | `ShiftService.OpenShift`, `PrepareCloseShift`, `CloseShift`, `PauseShift`, `ResumeShift` |
| `Catalog.cs` | `CatalogService.ListCategories`, `SearchProducts` |
| `Sale.cs` | `SalesService.CreateCart`, `AddItem`, `UpdateQuantity`, `RemoveLine`, `AssociateMember`, `AttachLocation`, `CancelSale`, `BeginPayment`, `SelectPaymentMethod`, `ProcessPayment`, `FinalizeTransaction`, `BillingService.ChargeToAccount`, `AgeVerificationService.ConfirmAge`, `ReceiptService.EmitReceipt`, and the questions of extensions |
| `Customers.cs` | `MemberService.SearchMembers` |
| `Stays.cs` | `StayService.GetLocationPlan`, `ListLocationStates`, `QuoteStays`, `ListStays`, `ListOccupiedLocations`, `CheckInStay`, `CheckOutStay`, `SalesService.AddStay`, `ExtendStay`, `SessionClockService` |
| `Nightclub.cs` | `StayService.GetCurrentStay`, `CatalogService.GetProductBySku` |
| `Deliveries.cs` | `SalesService.SearchTransactions`, `GetTransaction` |
| `OnlineBooking.cs` | `SessionService.OpenServiceSession`, `CustomerAccountService.SignIn`, then a cart: `AddStay`, `BeginPayment`, `ProcessPayment`, `FinalizeTransaction` |

## Rules this example follows

- **The engine decides, the screen shows.** Prices, taxes, totals, change due, rights, which sites are free, whether a guest
  may leave with an unpaid account: all come from StillDeep. A refusal comes back as an `RpcException`;
  `StillDeepPost.Explain` gives its text in the screen language, and the window shows it.
- **Each window says who may open it.** Every view and dialog declares its rule (`[RequiresPermission]`, `[SignedInPage]`,
  `[PublicPage]`), judged by `Employees.CanView` on the rights of the session: a tab the employee may not open is not built, and
  the work screen is dropped when they sign out.
- **A payment is never taken twice.** After a lost answer, the same request goes again with the same `idempotency_key`: the
  register returns its first answer.
- **One cart per post.** A stay, groceries and an admission go into the same sale and are paid together.
- **Extensions and items may ask before they accept** (the age of a buyer, for example). `Sale` asks the question and sends
  the same gesture again with the answer.
- **Money is integer cents** (`Money.Cents`), quantities are thousandths of a unit (`Quantity.MilliUnits`). No floating point.
- **StillDeep has no "delivered" state and counts no one at the door**: the staff app lists what was ordered today, the
  nightclub sells admissions. Nothing is imitated.

## Run

A plain clone runs against the hosted demo server: the StillDeep packages committed in `Core/` at the root are restored by
the build, and each program connects with the sealed demo identity.

```bat
dotnet run --project Example\FrontDesk
dotnet run --project Example\Store
dotnet run --project Example\Nightclub
dotnet run --project Example\Staff
```

The four posts are Windows only. The website runs on any system and answers on <http://localhost:5290>:

```bash
dotnet run --project Example/Website
```

`pos.json` next to each executable holds `demo_mode: true` and the kind of post it plays (`demo_post`); the server address
is not in it but in `demo-identity.enc`, the same file as the full programs (see "Talking to the server" in the root
[README](../README.md#talking-to-the-server)). On one machine a simple program is the same post as its full version, and a
post runs in one program at a time: close the full one first. `--lang en` shows the screens in English. Demo employees:
`accueil1`, `depanneur1`, `disco1`, `patrouille1`; guest of the website: `campeur1@example.com`; password `stilldeep123`.
