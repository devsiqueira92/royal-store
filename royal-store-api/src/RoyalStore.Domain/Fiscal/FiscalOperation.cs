namespace RoyalStore.Domain.Fiscal;

/// <summary>What is being done with the goods: the same product is taxed differently in each. Stored by name.</summary>
public enum FiscalOperation
{
    Sale = 1,
    SaleReturn = 2,

    /// <summary>Gift, bonus or donation.</summary>
    Gift = 3,

    /// <summary>Between places of the same store.</summary>
    Transfer = 4,
}
