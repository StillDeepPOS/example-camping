using StillDeep.Intelligence.Client;

namespace StillDeep.Examples.Camping.Website.Site;

/// <summary>
/// Refusals in the camper's words, in the page's language: the website's first, then the texts of the codes of its post
/// (<see cref="RefusalTexts"/> of <see cref="SiteContract"/>).
/// </summary>
internal static class Messages
{
    private static SiteContract? s_contract;

    /// <summary>
    /// The contract of the website's post, whose refusal texts serve the codes the website does not name; null when
    /// stopped.
    /// </summary>
    public static void Use(SiteContract? contract) => Volatile.Write(ref s_contract, contract);

    public static string Explain(string? code)
    {
        SiteContract? contract = Volatile.Read(ref s_contract);
        return Explain(code, SiteLanguage.IsEnglish, contract?.French.Refusals, contract?.English.Refusals);
    }

    /// <summary>
    /// The refusal in a language, with the post's tables in French and in English (absent: the general text).
    /// </summary>
    internal static string Explain(string? code, bool english, RefusalTexts? frenchTexts, RefusalTexts? englishTexts)
        => english ? English(code, frenchTexts, englishTexts) : French(code, frenchTexts);

    private static string French(string? code, RefusalTexts? texts) => code switch
    {
        "store_closed" or "service_shift_unavailable" or "no_open_shift" or "shift_not_open" or "shift_closed"
            => "La réservation en ligne est momentanément fermée. Réessayez dans un instant.",
        "post_closed" => "La réservation en ligne est fermée en dehors de ses heures d'ouverture. Revenez pendant les heures d'ouverture.",
        "service_shift_reopening" => "La réservation en ligne commence sa nouvelle journée. Réessayez dans un instant.",
        "sign_in_required" => "Connectez-vous pour réserver, payer votre compte ou commander.",
        "session_expired" => "Votre session est terminée : connectez-vous de nouveau.",
        "sign_in_invalid" => "Entrez votre courriel et votre mot de passe.",
        "sign_in_refused" or "invalid_credentials" => "Courriel ou mot de passe incorrect.",
        "second_factor_unsupported" => "Votre compte demande une double authentification : connectez-vous au site officiel.",
        "dates_invalid" => "Choisissez une arrivée à partir d'aujourd'hui et un départ après l'arrivée (au plus 30 nuits).",
        "party_invalid" => "Le groupe compte de 1 personne à la capacité de l'emplacement.",
        "hours_invalid" => "Choisissez une heure de début à venir et de 1 à 4 heures.",
        "location_unknown" => "Cet emplacement ne se réserve pas en ligne.",
        "order_unknown" => "Cette commande est introuvable. Recommencez.",
        "order_expired" => "Le délai pour payer est écoulé : la réservation a été libérée. Recommencez.",
        "sale_unconfirmed" => "Nous vérifions votre paiement. Réessayez dans un instant : il ne sera jamais pris deux fois.",
        "delivery_no_stay" => "La livraison se commande quand vous logez au camping.",
        "delivery_empty" => "Choisissez au moins un article.",
        "tip_invalid" => "Choisissez un pourboire de la liste.",
        "account_settled" => "Votre compte est à zéro : rien à payer.",
        "account_none_chosen" => "Cochez au moins une facture à payer.",
        "camp_card_unknown" => "Cette Carte Camping n'est pas à vous.",
        "card_empty" => "Le solde de la Carte Camping ne couvre pas la commande : payez par carte de crédit.",
        "card_holder_invalid" => "Entrez le nom inscrit sur la carte.",
        "card_number_invalid" => "Le numéro de carte n'est pas valide.",
        "card_expiry_invalid" => "Entrez la date d'expiration au format MM/AA.",
        "card_expired_payment" => "Cette carte est expirée.",
        "card_code_invalid_payment" => "Entrez les 3 ou 4 chiffres du code de sécurité.",
        "payment_method_missing" => "Le paiement par carte n'est pas activé pour le site.",
        _ => texts?.Of(code) ?? "La commande n'a pas pu être traitée. Réessayez.",
    };

    private static string English(string? code, RefusalTexts? frenchTexts, RefusalTexts? texts) => code switch
    {
        "store_closed" or "service_shift_unavailable" or "no_open_shift" or "shift_not_open" or "shift_closed"
            => "Online booking is closed for a moment. Try again shortly.",
        "post_closed" => "Online booking is closed outside its opening hours. Come back during opening hours.",
        "service_shift_reopening" => "Online booking is starting its new day. Try again shortly.",
        "sign_in_required" => "Sign in to book, pay your account or order.",
        "session_expired" => "Your session has ended: sign in again.",
        "sign_in_invalid" => "Enter your email and your password.",
        "sign_in_refused" or "invalid_credentials" => "Wrong email or password.",
        "second_factor_unsupported" => "Your account requires two-factor authentication: sign in on the official website.",
        "dates_invalid" => "Choose an arrival from today on and a departure after the arrival (30 nights at most).",
        "party_invalid" => "The party counts from 1 person up to the capacity of the site.",
        "hours_invalid" => "Choose a start time still to come and from 1 to 4 hours.",
        "location_unknown" => "This site cannot be booked online.",
        "order_unknown" => "This order cannot be found. Start over.",
        "order_expired" => "The time to pay is over: the booking was released. Start over.",
        "sale_unconfirmed" => "We are checking your payment. Try again in a moment: it is never taken twice.",
        "delivery_no_stay" => "Delivery can be ordered while you are staying at the campground.",
        "delivery_empty" => "Choose at least one item.",
        "tip_invalid" => "Choose a tip from the list.",
        "account_settled" => "Your account is at zero: nothing to pay.",
        "account_none_chosen" => "Check at least one invoice to pay.",
        "camp_card_unknown" => "This Camping Card is not yours.",
        "card_empty" => "The Camping Card balance does not cover the order: pay by credit card.",
        "card_holder_invalid" => "Enter the name printed on the card.",
        "card_number_invalid" => "The card number is not valid.",
        "card_expiry_invalid" => "Enter the expiry date as MM/YY.",
        "card_expired_payment" => "This card has expired.",
        "card_code_invalid_payment" => "Enter the 3 or 4 digits of the security code.",
        "payment_method_missing" => "Card payment is not enabled for the website.",
        _ => Post(code, frenchTexts, texts) ?? "The order could not be processed. Try again.",
    };

    /// <summary>
    /// The post's English text; a code without an English translation (the table then returns the French one) has none.
    /// </summary>
    private static string? Post(string? code, RefusalTexts? frenchTexts, RefusalTexts? texts)
        => texts?.Of(code) is { } english && !string.Equals(english, frenchTexts?.Of(code), StringComparison.Ordinal)
            ? english
            : null;
}
