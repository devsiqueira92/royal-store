using RoyalStore.Domain.Common;
using RoyalStore.Domain.Customers;
using RoyalStore.Domain.Primitives;
using RoyalStore.Domain.Sellers;

namespace RoyalStore.Domain.Profiles;

public sealed class Profile : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    /// <summary>
    /// CPF (11 digits) or CNPJ (14 characters, alphanumeric format included), normalized. Seller
    /// onboarding only takes a CPF; the account page ("Dados cadastrais") takes either, since an
    /// owner may register the store's CNPJ.
    /// </summary>
    public string? Document { get; private set; }
    public string? Email { get; private set; }
    public string? DisplayName { get; private set; }
    public DateOnly? BirthDate { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public bool IsComplete => CompletedAt is not null;

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private Profile() : base(Guid.NewGuid()) { }

    private Profile(Guid id, Guid tenantId, string fullName, string userId)
        : base(id)
    {
        TenantId = tenantId;
        FullName = fullName;
        UserId = userId;
    }

    /// <summary>
    /// Empty profile for a new user. <paramref name="document"/> is the CPF or CNPJ given at sign-up by the store's
    /// owner: it prefills the onboarding's personal data, where it can still be changed. A value that is not a
    /// valid CPF or CNPJ is left out rather than failing the sign-up.
    /// </summary>
    public static Result<Profile> CreateStub(Guid tenantId, string userId, string? document = null)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("profile.tenant_required", "Tenant identifier is required.");

        if (string.IsNullOrWhiteSpace(userId))
            return Error.Validation("profile.user_required", "User identifier is required.");

        var profile = new Profile(Guid.NewGuid(), tenantId, string.Empty, userId);

        if (!string.IsNullOrWhiteSpace(document))
        {
            var normalized = DocumentValidator.Normalize(document);
            if (DocumentValidator.IsValid(normalized))
                profile.Document = normalized;
        }

        return profile;
    }

    public static Result<Profile> CreateForOnboarding(Guid tenantId, string fullName, string userId)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("profile.tenant_required", "Tenant identifier is required.");

        if (string.IsNullOrWhiteSpace(fullName))
            return Error.Validation("profile.full_name_required", "Full name is required.");

        fullName = fullName.Trim();
        if (fullName.Length > 150)
            return Error.Validation("profile.full_name_too_long", "Full name must not exceed 150 characters.");

        if (string.IsNullOrWhiteSpace(userId))
            return Error.Validation("profile.user_required", "User identifier is required.");

        return new Profile(Guid.NewGuid(), tenantId, fullName, userId);
    }

    public static Result<Profile> CreateOnboarded(Guid tenantId, string fullName, string? phone, string userId)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("profile.tenant_required", "Tenant identifier is required.");

        if (string.IsNullOrWhiteSpace(fullName))
            return Error.Validation("profile.full_name_required", "Full name is required.");

        fullName = fullName.Trim();
        if (fullName.Length > 150)
            return Error.Validation("profile.full_name_too_long", "Full name must not exceed 150 characters.");

        if (!string.IsNullOrWhiteSpace(phone))
        {
            phone = phone.Trim();
            if (phone.Length > 20)
                return Error.Validation("profile.phone_too_long", "Phone must not exceed 20 characters.");
        }
        else
        {
            phone = null;
        }

        if (string.IsNullOrWhiteSpace(userId))
            return Error.Validation("profile.user_required", "User identifier is required.");

        var profile = new Profile(Guid.NewGuid(), tenantId, fullName, userId)
        {
            Phone = phone,
            CompletedAt = DateTimeOffset.UtcNow
        };

        return profile;
    }

    public Result CompleteOnboarding(string fullName, string phone, string? cpf, string email)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return Result.Failure(Error.Validation("profile.full_name_required", "Full name is required."));

        fullName = fullName.Trim();
        if (fullName.Length > 150)
            return Result.Failure(Error.Validation("profile.full_name_too_long", "Full name must not exceed 150 characters."));

        if (string.IsNullOrWhiteSpace(phone))
            return Result.Failure(Error.Validation("profile.phone_required", "Phone is required."));

        phone = phone.Trim();
        if (phone.Length > 20)
            return Result.Failure(Error.Validation("profile.phone_too_long", "Phone must not exceed 20 characters."));

        if (string.IsNullOrWhiteSpace(email))
            return Result.Failure(Error.Validation("profile.email_required", "Email is required."));

        email = email.Trim().ToLowerInvariant();

        // The document is immutable once set: ignore the incoming CPF if we already have one.
        if (string.IsNullOrWhiteSpace(Document))
        {
            var normalizedCpf = CpfValidator.Normalize(cpf ?? string.Empty);
            if (!CpfValidator.IsValid(normalizedCpf))
                return Result.Failure(Error.Validation("profile.invalid_cpf", "CPF is invalid."));
            Document = normalizedCpf;
        }

        FullName = fullName;
        Phone = phone;
        Email = email;

        // Stamp completion once; later profile edits never move or clear it.
        CompletedAt ??= DateTimeOffset.UtcNow;

        return Result.Success();
    }

    public Result UpdateProfile(string fullName, string? phone, string? email)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return Result.Failure(Error.Validation("profile.full_name_required", "Full name is required."));

        fullName = fullName.Trim();
        if (fullName.Length > 150)
            return Result.Failure(Error.Validation("profile.full_name_too_long", "Full name must not exceed 150 characters."));

        if (!string.IsNullOrWhiteSpace(phone))
        {
            phone = phone.Trim();
            if (phone.Length > 20)
                return Result.Failure(Error.Validation("profile.phone_too_long", "Phone must not exceed 20 characters."));
        }
        else
        {
            phone = null;
        }

        if(!string.IsNullOrWhiteSpace(email))
        {
            email = email.Trim().ToLowerInvariant();
        }
        else
        {
            email = null;
        }

        FullName = fullName;
        Phone = phone;
        Email = email;

        // Defensive: this method should only ever run against a row that already exists,
        // but stamp completion if somehow missing so IsComplete never regresses.
        CompletedAt ??= DateTimeOffset.UtcNow;

        return Result.Success();
    }

    public const int FullNameMaxLength = 150;
    public const int DisplayNameMaxLength = 60;
    public const int PhoneMaxLength = 20;

    /// <summary>
    /// Account page "Dados cadastrais" (068). Unlike <see cref="CompleteOnboarding"/>, the document
    /// may be replaced here — a CPF or a CNPJ: the account page exposes an explicit "edit document"
    /// action. Uniqueness inside the tenant is checked by the caller (it needs the repository).
    /// </summary>
    public Result UpdatePersonalData(
        string fullName,
        string? displayName,
        string? document,
        string? phone,
        DateOnly? birthDate,
        DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return Result.Failure(Error.Validation("profile.full_name_required", "Full name is required."));

        fullName = fullName.Trim();
        if (fullName.Length > FullNameMaxLength)
            return Result.Failure(Error.Validation("profile.full_name_too_long",
                $"Full name must not exceed {FullNameMaxLength} characters."));

        displayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        if (displayName?.Length > DisplayNameMaxLength)
            return Result.Failure(Error.Validation("profile.display_name_too_long",
                $"Display name must not exceed {DisplayNameMaxLength} characters."));

        string? normalizedDocument = null;
        if (!string.IsNullOrWhiteSpace(document))
        {
            normalizedDocument = DocumentValidator.Normalize(document);
            if (!DocumentValidator.IsValid(normalizedDocument))
                return Result.Failure(Error.Validation("profile.invalid_document", "CPF or CNPJ is invalid."));
        }

        string? normalizedPhone = null;
        if (!string.IsNullOrWhiteSpace(phone))
        {
            normalizedPhone = new string(phone.Where(char.IsAsciiDigit).ToArray());
            if (normalizedPhone.Length is not (10 or 11))
                return Result.Failure(Error.Validation("profile.invalid_phone",
                    "Phone must have 10 or 11 digits, area code included."));
        }

        if (birthDate is { } date && (date > today || date < today.AddYears(-120)))
            return Result.Failure(Error.Validation("profile.invalid_birth_date", "Birth date is invalid."));

        FullName = fullName;
        DisplayName = displayName;
        // Never clear a document already on file: a blank value means "unchanged".
        Document = normalizedDocument ?? Document;
        Phone = normalizedPhone;
        BirthDate = birthDate;

        return Result.Success();
    }
}
