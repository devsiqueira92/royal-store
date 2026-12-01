namespace RoyalStore.Domain.Payments;

/// <summary>
/// Which payment method a catalog <see cref="Payment"/> is. Replaces the English display name the
/// catalog used to store: clients translate the enum (key <c>paymentMethodType.{Name}</c>) into
/// the user's language, and every record that names a method (catalog, cash movements, receipts,
/// dashboard) carries this value instead of text. Values match the fiscal code each method is
/// seeded with (<see cref="FiscalPaymentType"/>), so the two never disagree.
/// </summary>
public enum PaymentMethodType
{
    Cash = 1,
    CreditCard = 3,
    DebitCard = 4,
    StoreCard = 5,
    GiftCard = 12,
    PixDynamic = 17,
    CashbackOrLoyalty = 19,
    PixStatic = 20,
    StoreCredit = 21,
}
