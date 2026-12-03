namespace RoyalStore.Domain.Payments;

/// <summary>
/// Which kind of payment method a catalog <see cref="Payment"/> is. Clients translate the enum (key
/// <c>paymentMethodType.{Name}</c>), and every record that names a method (cash movements, receipts,
/// dashboard) carries this value instead of text. Values are the fiscal codes
/// (<see cref="FiscalPaymentType"/>), so the two never disagree. Several catalog entries may share
/// one type ("Boleto à vista", "Boleto 15 dias"); <see cref="Payment.Name"/> tells them apart.
/// </summary>
public enum PaymentMethodType
{
    Cash = 1,
    CreditCard = 3,
    DebitCard = 4,
    StoreCard = 5,
    GiftCard = 12,
    BankSlip = 15,
    PixDynamic = 17,
    CashbackOrLoyalty = 19,
    PixStatic = 20,
    StoreCredit = 21,
    Other = 99,
}
