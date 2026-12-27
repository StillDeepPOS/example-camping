using StillDeep.Intelligence.Contracts.V1;

namespace StillDeep.Examples.Camping.Common;

/// <summary>The campground's payment methods, by the screen that takes the payment.</summary>
public static class CampPayments
{
    /// <summary>
    /// Card paid on the booking website (<c>card_web</c> of the demo data): the camper types it online. A counter has
    /// no terminal tied to the website and does not offer it.
    /// </summary>
    public const string WebCardCode = "card_web";

    /// <summary>
    /// Methods a counter offers: those the post gives a button (<c>offered_at_checkout</c>: no integrated terminal, no
    /// stored-value card, which pays through its own code), without the website's card.
    /// </summary>
    public static IReadOnlyList<PaymentMethodInfo> AtCounter(IEnumerable<PaymentMethodInfo> methods)
    {
        ArgumentNullException.ThrowIfNull(methods);
        return [.. methods.Where(m => m.OfferedAtCheckout && m.Code != WebCardCode)];
    }
}
