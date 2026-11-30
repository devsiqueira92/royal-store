using System.Net.Mail;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Billing;

/// <summary>
/// The store's fiscal data and invoice address ("Dados de cobrança", 068). One per tenant.
/// Optional during onboarding — a store can sell without it — but required before an invoice can be
/// issued to it, which <see cref="IsReadyForInvoicing"/> expresses.
/// </summary>
public sealed class BillingProfile : Entity, IAuditableEntity
{
    public const int LegalNameMaxLength = 150;
    public const int StateRegistrationMaxLength = 20;
    public const int FinanceEmailMaxLength = 254;
    public const string StateRegistrationExempt = "ISENTO";

    public Guid TenantId { get; private set; }
    public string LegalName { get; private set; } = string.Empty;
    public string Cnpj { get; private set; } = string.Empty;
    public string StateRegistration { get; private set; } = string.Empty;
    public string FinanceEmail { get; private set; } = string.Empty;
    public BillingAddress Address { get; private set; } = null!;

    /// <summary>Customer id at the billing provider (Stripe <c>cus_…</c>), once one exists.</summary>
    public string? ExternalCustomerId { get; private set; }

    public bool IsReadyForInvoicing => !string.IsNullOrEmpty(Cnpj) && Address is not null;

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private BillingProfile() : base(Guid.NewGuid()) { }

    private BillingProfile(Guid tenantId) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
    }

    public static Result<BillingProfile> Create(Guid tenantId, string legalName, string cnpj,
        string stateRegistration, string financeEmail, BillingAddress address)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("billing.tenant_required", "Tenant identifier is required.");

        var profile = new BillingProfile(tenantId);
        var update = profile.Update(legalName, cnpj, stateRegistration, financeEmail, address);
        return update.IsSuccess ? profile : update.Error;
    }

    public Result Update(string legalName, string cnpj, string stateRegistration, string financeEmail,
        BillingAddress address)
    {
        if (string.IsNullOrWhiteSpace(legalName))
            return Result.Failure(Error.Validation("billing.legal_name_required", "Legal name is required."));

        legalName = legalName.Trim();
        if (legalName.Length > LegalNameMaxLength)
            return Result.Failure(Error.Validation("billing.legal_name_too_long",
                $"Legal name must not exceed {LegalNameMaxLength} characters."));

        var normalizedCnpj = CnpjValidator.Normalize(cnpj ?? string.Empty);
        if (!CnpjValidator.IsValid(normalizedCnpj))
            return Result.Failure(Error.Validation("billing.invalid_cnpj", "CNPJ is invalid."));

        var normalizedRegistration = NormalizeStateRegistration(stateRegistration);
        if (normalizedRegistration is null)
            return Result.Failure(Error.Validation("billing.invalid_state_registration",
                $"State registration must be digits only or {StateRegistrationExempt}."));

        var normalizedEmail = financeEmail?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalizedEmail.Length is 0 or > FinanceEmailMaxLength || !MailAddress.TryCreate(normalizedEmail, out _))
            return Result.Failure(Error.Validation("billing.invalid_finance_email", "Finance e-mail is invalid."));

        if (address is null)
            return Result.Failure(Error.Validation("billing.address_required", "Billing address is required."));

        LegalName = legalName;
        Cnpj = normalizedCnpj;
        StateRegistration = normalizedRegistration;
        FinanceEmail = normalizedEmail;
        Address = address;

        return Result.Success();
    }

    public Result LinkExternalCustomer(string externalCustomerId)
    {
        if (string.IsNullOrWhiteSpace(externalCustomerId))
            return Result.Failure(Error.Validation("billing.external_customer_required", "External customer id is required."));

        ExternalCustomerId = externalCustomerId.Trim();
        return Result.Success();
    }

    /// <summary>Digits only (punctuation stripped), or the literal <c>ISENTO</c>; null when invalid.</summary>
    private static string? NormalizeStateRegistration(string? value)
    {
        var trimmed = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (trimmed == StateRegistrationExempt)
            return trimmed;

        var digits = string.Concat(trimmed.Where(char.IsAsciiDigit));
        var onlyDigitsAndPunctuation = trimmed.All(c => char.IsAsciiDigit(c) || c is '.' or '-' or '/');

        return onlyDigitsAndPunctuation && digits.Length is > 0 and <= StateRegistrationMaxLength ? digits : null;
    }
}
