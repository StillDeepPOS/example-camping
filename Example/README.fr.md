# Camping simple

> [English version](README.md) · [README principal en français](../README.fr.md)

Le plus petit exemple lisible des cinq programmes du camping, en WinForms ordinaire (contrôles standard, sans style, sans
composant externe) et, pour le site, en trois petites pages. L'intérêt n'est pas dans les écrans : il est dans **la façon dont
un écran parle à StillDeep**. Les programmes complets de ce dépôt sont dans `Camping/`.

## Où regarder

| Projet | Contenu |
|---|---|
| `Lib/Core` (`SimpleCamping.Core`) | **Tous les appels à StillDeep, et rien d'autre.** Aucune fenêtre, aucune référence à WinForms. Commencez ici. |
| `Lib/Forms` (`SimpleCamping.Forms`) | Les fenêtres communes aux quatre postes : connexion, ouverture et fermeture du quart, catalogue, panier, paiement, recherche de client et d'emplacement, questions des extensions. Affichage seulement : elles appellent `SimpleCamping.Core`, jamais le contrat. |
| `FrontDesk` | Onglet Séjours (arrivées, campeurs sur place, départs, prolongation) et onglet Nouveau séjour (quadrillé des terrains : un clic sur un terrain libre le réserve) ; un séjour se paie dans le panier à côté |
| `Store` | Le dépanneur : catalogue et panier, mis au compte d'un client ou de l'occupant d'un emplacement |
| `Nightclub` | Onglet Entrée (entrée de soirée, entrée campeur, vestiaire) et le bar |
| `Staff` | Livraisons du jour, campeurs sur place, vente au terrain |
| `Website` | Quadrillé des terrains, connexion, paiement : trois pages rendues au serveur, sans script ni base |

### `SimpleCamping.Core`, un fichier par sujet

| Fichier | Appels du contrat |
|---|---|
| `StillDeepPost.cs` | Démarre le poste dans ce processus (`StillDeep.Pos.Lib`), ouvre le contrat sur son lien direct, suit la session. |
| `Employees.cs` | `UserService.ListUsersForPost`, `SessionService.SignIn` / `SignOut` |
| `ShiftDesk.cs` | `ShiftService.OpenShift`, `PrepareCloseShift`, `CloseShift`, `PauseShift`, `ResumeShift` |
| `Catalog.cs` | `CatalogService.ListCategories`, `SearchProducts` |
| `Sale.cs` | `SalesService.CreateCart`, `AddItem`, `UpdateQuantity`, `RemoveLine`, `AssociateMember`, `AttachLocation`, `CancelSale`, `BeginPayment`, `SelectPaymentMethod`, `ProcessPayment`, `FinalizeTransaction`, `BillingService.ChargeToAccount`, `AgeVerificationService.ConfirmAge`, `ReceiptService.EmitReceipt`, et les questions des extensions |
| `Customers.cs` | `MemberService.SearchMembers` |
| `Stays.cs` | `StayService.GetLocationPlan`, `ListLocationStates`, `QuoteStays`, `ListStays`, `ListOccupiedLocations`, `CheckInStay`, `CheckOutStay`, `SalesService.AddStay`, `ExtendStay`, `SessionClockService` |
| `Nightclub.cs` | `StayService.GetCurrentStay`, `CatalogService.GetProductBySku` |
| `Deliveries.cs` | `SalesService.SearchTransactions`, `GetTransaction` |
| `OnlineBooking.cs` | `SessionService.OpenServiceSession`, `CustomerAccountService.SignIn`, puis un panier : `AddStay`, `BeginPayment`, `ProcessPayment`, `FinalizeTransaction` |

## Règles que suit cet exemple

- **Le moteur décide, l'écran montre.** Prix, taxes, totaux, monnaie à rendre, droits, terrains libres, départ d'un client
  dont le compte n'est pas réglé : tout vient de StillDeep. Un refus revient en `RpcException` ; `StillDeepPost.Explain` en
  donne le texte dans la langue de l'écran, et la fenêtre le montre.
- **Chaque fenêtre dit qui peut l'ouvrir.** Chaque vue et chaque boîte déclare sa règle (`[RequiresPermission]`,
  `[SignedInPage]`, `[PublicPage]`), jugée par `Employees.CanView` sur les droits de la session : un onglet auquel l'employé n'a
  pas accès n'est pas construit, et l'écran de travail disparaît à la déconnexion.
- **Un paiement n'est jamais pris deux fois.** Après une réponse perdue, la même demande repart avec la même
  `idempotency_key` : la caisse rend sa première réponse.
- **Un panier par poste.** Un séjour, de l'épicerie et une entrée vont dans la même vente et se paient ensemble.
- **Une extension ou un article peut poser une question avant d'accepter** (l'âge de l'acheteur, par exemple). `Sale` pose la
  question et refait le même geste avec la réponse.
- **L'argent est en cents entiers** (`Money.Cents`), les quantités en millièmes d'unité (`Quantity.MilliUnits`). Jamais de
  virgule flottante.
- **StillDeep n'a pas d'état « livré » et ne compte personne à la porte** : l'application des employés liste ce qui a été
  commandé aujourd'hui, la discothèque vend des entrées. Rien n'est imité.

## Lancer

Un simple clone tourne sur le serveur de démonstration hébergé : la compilation restaure les paquets StillDeep du dossier
`Core/` de la racine, et chaque programme se connecte avec l'identité de démonstration scellée.

```bat
dotnet run --project Example\FrontDesk
dotnet run --project Example\Store
dotnet run --project Example\Nightclub
dotnet run --project Example\Staff
```

Les quatre postes sont Windows seulement. Le site tourne sur tout système et répond sur <http://localhost:5290> :

```bash
dotnet run --project Example/Website
```

Le `pos.json` à côté de chaque exécutable porte `demo_mode: true` et la sorte de poste qu'il joue (`demo_post`) ; l'adresse
du serveur n'y est pas, elle est dans `demo-identity.enc`, le même fichier que les programmes complets (voir « Communiquer
avec le serveur » du [README](../README.fr.md#communiquer-avec-le-serveur) principal). Sur une même machine, un programme
simple est le même poste que sa version complète, et un poste tourne dans un seul programme à la fois : fermez d'abord la
version complète. `--lang en` affiche les écrans en anglais. Employés de démonstration : `accueil1`, `depanneur1`, `disco1`,
`patrouille1` ; campeur du site : `campeur1@example.com` ; mot de passe `stilldeep123`.
