using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Billing;

/// <summary>
/// An integration a store can switch on for a recurring fee (Focus NFe issuing, WhatsApp/Chatwoot, Mercado
/// Livre…). Becomes one Stripe subscription item on the store's subscription. Platform data: no TenantId.
/// </summary>
public sealed class IntegrationAddon : Entity, IAuditableEntity
{
    public const int CodeMaxLength = 40;
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    /// <summary>What the code checks to enable the integration (<c>FISCAL-FOCUS</c>, <c>WHATSAPP</c>…).</summary>
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    /// <summary>Stripe recurring price (<c>price_…</c>) added as a subscription item.</summary>
    public string StripePriceId { get; private set; } = string.Empty;

    public long AmountInCents { get; private set; }
    public string Currency { get; private set; } = BillingMoney.DefaultCurrency;
    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private IntegrationAddon() : base(Guid.NewGuid()) { }

    public static Result<IntegrationAddon> Create(string code, string name, string? description,
        string stripePriceId, long amountInCents)
    {
        var normalizedCode = BillingCode.Normalize(code, CodeMaxLength, "billing_addon");
        if (normalizedCode.IsFailure)
            return normalizedCode.Error;

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > NameMaxLength)
            return Error.Validation("billing_addon.invalid_name", $"Name is required and must not exceed {NameMaxLength} characters.");

        description = description?.Trim() ?? string.Empty;
        if (description.Length > DescriptionMaxLength)
            return Error.Validation("billing_addon.description_too_long",
                $"Description must not exceed {DescriptionMaxLength} characters.");

        var priceId = BillingCode.ProviderId(stripePriceId, "price_", "billing_addon");
        if (priceId.IsFailure)
            return priceId.Error;

        if (amountInCents <= 0)
            return Error.Validation("billing_addon.invalid_amount", "Amount must be greater than zero.");

        return new IntegrationAddon
        {
            Code = normalizedCode.Value,
            Name = name.Trim(),
            Description = description,
            StripePriceId = priceId.Value,
            AmountInCents = amountInCents,
            IsActive = true,
        };
    }
}
