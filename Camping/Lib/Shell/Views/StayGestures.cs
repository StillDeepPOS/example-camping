using Avalonia.Controls;
using StillDeep.Examples.Camping.Common;
using StillDeep.Examples.Camping.Shell.Dialogs;
using StillDeep.Intelligence.Client;
using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Shell.Views;

/// <summary>
/// What an employee does with a stay, the same on the map and on the arrivals: arrival, departure (the account first),
/// more nights, another site, account, purchases. A gesture is offered when the engine would accept it
/// (<c>Stay.can_*</c>) and the employee has the right.
/// </summary>
/// <param name="run">Runs a gesture of the screen and tells its refusal.</param>
/// <param name="changed">The stay changed at the server: the screen reads again.</param>
internal sealed class StayGestures(PosContext context, StaysCore core, Func<Func<Task>, Task> run, Func<Task> changed)
{
    private const string Manage = "stay.manage";
    private const string Sell = "sales.create_cart";
    private const string SeeCustomers = "member.search";

    private Lang Lang => context.Lang;

    private string L(string french, string english) => Lang.L(french, english);

    /// <summary>Buttons of a stay; empty for a blocking or a stay that is over.</summary>
    public WrapPanel Buttons(Stay stay)
    {
        ArgumentNullException.ThrowIfNull(stay);
        WrapPanel buttons = new() { ItemSpacing = 6, LineSpacing = 6 };
        if (!StayText.IsGuest(stay) || !stay.Live) return buttons;
        bool manage = context.Screen.Can(Manage);
        if (manage && stay.CanCheckIn) Add(L("Arrivée", "Check in"), () => CheckInAsync(stay), "primary");
        if (manage && stay.CanCheckOut) Add(L("Départ", "Check out"), () => CheckOutAsync(stay), stay.InHouse ? "primary" : "action");
        if (stay.CanExtend && stay.BookingUnit == StayBookingUnit.Night && context.Screen.Can(Sell)) Add(L("Prolonger", "Extend"), () => ExtendAsync(stay));
        if (manage) Add(L("Changer de terrain", "Change site"), () => MoveAsync(stay));
        if (stay.MemberId.Length > 0 && context.Screen.Can(SeeCustomers)) Add(L("Compte", "Account"), () => AccountAsync(stay));
        if (stay.InHouse && context.Screen.Can(Sell)) Add(L("Vendre à ce terrain", "Sell to this site"), () => SellAsync(stay));
        return buttons;

        void Add(string text, Func<Task> gesture, string style = "action")
        {
            Button button = new() { Content = text, Classes = { style }, FontSize = 13, MinHeight = 30 };
            button.Click += async (_, _) =>
            {
                button.IsEnabled = false;
                await run(gesture);
                button.IsEnabled = true;
            };
            buttons.Children.Add(button);
        }
    }

    private async Task CheckInAsync(Stay stay)
    {
        Stay arrived = await core.CheckInAsync(stay.StayId);
        context.Shell?.NotifySuccess(L($"{arrived.MemberDisplayName} est arrivé sur {StayText.Where(arrived)}.", $"{arrived.MemberDisplayName} checked in on {StayText.Where(arrived)}."));
        await changed();
    }

    private async Task CheckOutAsync(Stay stay)
    {
        StayCheckOutResponse left = await core.CheckOutAsync(stay.StayId);
        if (left.Unsettled is { } account)
        {
            switch (await UnsettledDialog.ShowAsync(context, stay, account))
            {
                case UnsettledDialog.Decision.Pay:
                    await AccountAsync(stay);
                    return;
                case UnsettledDialog.Decision.Leave:
                    left = await core.CheckOutAsync(stay.StayId, force: true);
                    break;
                default:
                    return;
            }
        }
        if (left.Stay is { } gone)
        {
            context.Shell?.NotifySuccess(L($"{gone.MemberDisplayName} est parti : {StayText.Where(gone)} est libre.", $"{gone.MemberDisplayName} checked out: {StayText.Where(gone)} is free."));
        }
        await changed();
    }

    /// <summary>More nights go into the sale, in the name of the guest.</summary>
    private async Task ExtendAsync(Stay stay)
    {
        DateTime leaves = context.Screen.Format.Wall(stay.EndsAt).Date;
        if (await DateDialog.ShowAsync(context, L("Prolonger le séjour", "Extend the stay"),
                L($"{stay.MemberDisplayName}, {StayText.Where(stay)}, part le {Lang.LongDay(leaves)}.", $"{stay.MemberDisplayName}, {StayText.Where(stay)}, leaves on {Lang.LongDay(leaves)}."),
                L("Nouveau départ", "New departure"), leaves.AddDays(1), L("Mettre au panier", "Add to cart")) is not { } departure)
        {
            return;
        }
        if (stay.MemberId.Length > 0 && context.Cart.Current is not { MemberId.Length: > 0 } && await core.SetCustomerAsync(stay.MemberId) is null) return;
        if (await core.ExtendAsync(stay.StayId, departure) is null) return;
        if (context.Shell is { } shell) await shell.ShowSaleAsync();
    }

    private async Task MoveAsync(Stay stay)
    {
        IReadOnlyList<StayLocation> free = await core.MoveTargetsAsync(stay.StayId);
        if (free.Count == 0)
        {
            context.Shell?.Notify(L("Aucun autre terrain n'est libre pour le reste de ce séjour.", "No other site is free for the rest of this stay."), warning: true);
            return;
        }
        Interaction question = new()
        {
            Code = "move_stay",
            Kind = InteractionKind.Choice,
            Required = true,
            Title = L("Changer de terrain", "Change site"),
            Message = L($"{stay.MemberDisplayName} quitte {StayText.Where(stay)}. Libres pour le reste du séjour ; le prix ne change pas.",
                $"{stay.MemberDisplayName} leaves {StayText.Where(stay)}. Free for the rest of the stay; the price does not change."),
        };
        question.Choices.AddRange(free.Select(site => new InteractionChoice { Value = site.LocationId, Label = site.DisplayName, Detail = SitePlan.Summary(site, Lang.Culture) }));
        if (await InteractionChoiceDialog.ShowAsync(context, question) is not { Length: > 0 } target) return;
        Stay moved = await core.MoveAsync(stay.StayId, target);
        context.Shell?.NotifySuccess(L($"{moved.MemberDisplayName} passe sur {StayText.Where(moved)}.", $"{moved.MemberDisplayName} moves to {StayText.Where(moved)}."));
        await changed();
    }

    private async Task AccountAsync(Stay stay)
    {
        if (context.Shell is { } shell) await shell.ShowAccountAsync(ContractIds.ToGuid(stay.MemberId));
    }

    /// <summary>The site of the stay becomes the one of the sale, its guest the customer when the sale has none (else asked).</summary>
    private async Task SellAsync(Stay stay)
    {
        if (await core.SetSiteAsync(stay.LocationId) is null) return;
        await SiteOccupant.AskAsync(context, stay.MemberId, stay.MemberDisplayName, StayText.Where(stay), core.SetCustomerAsync);
        if (context.Shell is { } shell) await shell.ShowSaleAsync();
    }
}
