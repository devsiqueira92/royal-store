namespace RoyalStore.Domain.Payments;

/// <summary>What a fee is charged for. The late ones are paid by the customer; the others cost the store.</summary>
public enum PaymentFeeType
{
    /// <summary>Taxa do banco.</summary>
    Bank = 1,

    /// <summary>Taxa da operadora/adquirente (MDR).</summary>
    Acquirer = 2,

    /// <summary>Tarifa por transação.</summary>
    Transaction = 3,

    /// <summary>Taxa de antecipação de recebíveis.</summary>
    Anticipation = 4,

    /// <summary>Taxa de emissão (boleto).</summary>
    Issuance = 5,

    /// <summary>Multa por atraso: charged once when the due date passes.</summary>
    LateFine = 6,

    /// <summary>Juros de mora: charged per <see cref="PaymentFee.Period"/> of delay.</summary>
    LateInterest = 7,

    Other = 99,
}

public enum FeeValueType
{
    /// <summary>Percent of the amount (2.5 = 2.5%).</summary>
    Percentage = 1,

    /// <summary>Amount in the store's currency.</summary>
    Fixed = 2,
}

/// <summary>How often a fee that accrues over time is charged.</summary>
public enum FeePeriod
{
    Daily = 1,
    Monthly = 2,
}
