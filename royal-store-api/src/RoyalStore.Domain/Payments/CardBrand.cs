namespace RoyalStore.Domain.Payments;

/// <summary>Card brands a payment method accepts. Values are the fiscal brand codes (NF-e <c>tBand</c>).</summary>
public enum CardBrand
{
    Visa = 1,
    Mastercard = 2,
    Amex = 3,
    Diners = 5,
    Elo = 6,
    Hipercard = 7,
    Aura = 8,
    Cabal = 9,
    Other = 99,
}
