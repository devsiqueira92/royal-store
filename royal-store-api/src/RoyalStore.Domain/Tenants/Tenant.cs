using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Tenants;

public class Tenant : Entity, IAuditableEntity
{
    private const int CpfLength = 11;

    public string StoreName { get; private set; } = string.Empty;
    public string Document { get; private set; } = string.Empty;
    public DocumentType DocumentType { get; private set; }
    public TenantStatus Status { get; private set; }

    /// <summary>The <see cref="ContactConsentTerms"/> the owner accepted at sign-up. Null: stores from before it.</summary>
    public int? ContactConsentVersion { get; private set; }
    public DateTimeOffset? ContactConsentAcceptedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    protected Tenant() : base(Guid.NewGuid()) { }

    private Tenant(Guid id, string storeName, string document, DocumentType documentType)
        : base(id)
    {
        StoreName = storeName;
        Document = document;
        DocumentType = documentType;
        Status = TenantStatus.Pending;
    }

    public static Result<Tenant> Create(string storeName, string document, DocumentType documentType)
    {
        if (string.IsNullOrWhiteSpace(storeName))
            return Error.Validation("tenant.store_name_required", "Store name is required.");

        storeName = storeName.Trim();

        if (storeName.Length < 2 || storeName.Length > 100)
            return Error.Validation("registration.invalid_store_name", "Store name must be between 2 and 100 characters.");

        if (!Enum.IsDefined(typeof(DocumentType), documentType))
            return Error.Validation("tenant.invalid_document_type", "Document type must be CNPJ or CPF.");

        // A CNPJ may be alphanumeric (IN RFB 2.229/2024); a CPF is digits only.
        var isCnpj = documentType == DocumentType.CNPJ;
        var normalized = isCnpj ? CnpjValidator.Normalize(document ?? string.Empty) : NormalizeDocument(document ?? string.Empty);

        var expectedLength = isCnpj ? CnpjValidator.Length : CpfLength;
        if (normalized.Length != expectedLength)
            return Error.Validation("registration.invalid_document",
                isCnpj
                    ? $"The provided CNPJ must have {expectedLength} characters (12 letters or digits and 2 check digits)."
                    : $"The provided CPF must have {expectedLength} digits.");

        var valid = isCnpj
            ? CnpjValidator.IsValid(normalized)
            : !IsAllSameDigits(normalized) && IsValidCpf(normalized);

        if (!valid)
            return Error.Validation("registration.invalid_document",
                $"The provided {documentType} is invalid.");

        var tenant = new Tenant(Guid.NewGuid(), storeName, normalized, documentType);
        tenant.RaiseDomainEvent(new TenantRegisteredDomainEvent(tenant.Id));
        return tenant;
    }

    public void Activate() => Status = TenantStatus.Active;

    /// <summary>Records the owner's consent: <paramref name="version"/> is the one that was on the screen.</summary>
    public Result AcceptContactConsent(int? version, DateTimeOffset now)
    {
        if (version is null)
            return Result.Failure(Error.Validation("registration.consent_required", "The consent is required."));

        // Another version published meanwhile is another text: the owner has to read it.
        if (version != ContactConsentTerms.Current.Version)
            return Result.Failure(Error.Conflict("registration.consent_outdated",
                "The consent text changed. Read the current one."));

        ContactConsentVersion = version;
        ContactConsentAcceptedAt = now;
        return Result.Success();
    }

    private static string NormalizeDocument(string document) =>
        new string(document.Where(char.IsDigit).ToArray());

    private static bool IsAllSameDigits(string digits) =>
        digits.Distinct().Count() == 1;

    private static bool IsValidCpf(string cpf)
    {
        // First check digit — weights: 10,9,8,7,6,5,4,3,2
        var sum = 0;
        for (var i = 0; i < 9; i++)
            sum += (cpf[i] - '0') * (10 - i);

        var remainder = sum % 11;
        var digit1 = remainder < 2 ? 0 : 11 - remainder;

        if (digit1 != cpf[9] - '0')
            return false;

        // Second check digit — weights: 11,10,9,8,7,6,5,4,3,2
        sum = 0;
        for (var i = 0; i < 10; i++)
            sum += (cpf[i] - '0') * (11 - i);

        remainder = sum % 11;
        var digit2 = remainder < 2 ? 0 : 11 - remainder;

        return digit2 == cpf[10] - '0';
    }
}
