using RoyalStore.Domain.Common;
using RoyalStore.Domain.Customers;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Suppliers;

public sealed class Supplier : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Cnpj { get; private set; }
    public string? Phone { get; private set; }

    /// <summary>Digits only — "80010-000" is stored as "80010000".</summary>
    public string? ZipCode { get; private set; }

    public string? Street { get; private set; }

    /// <summary>Free text, so "S/N" and suffixes like "12A" are valid.</summary>
    public string? Number { get; private set; }

    public string? Neighborhood { get; private set; }
    public string? City { get; private set; }

    /// <summary>Upper-case UF code, e.g. "PR".</summary>
    public string? State { get; private set; }

    public string? Complement { get; private set; }
    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private Supplier() : base(Guid.NewGuid()) { }

    private Supplier(Guid id, Guid tenantId, string name)
        : base(id)
    {
        TenantId = tenantId;
        Name = name;
        IsActive = true;
    }

    private static Result<(string Name, string? Cnpj, string? Phone, PostalAddress Address)> ValidateFields(
        string name, string? cnpj, string? phone, SupplierAddress address)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("supplier.name_required", "Supplier name is required.");

        name = name.Trim();
        if (name.Length > 150)
            return Error.Validation("supplier.name_too_long", "Supplier name must not exceed 150 characters.");

        if (!string.IsNullOrWhiteSpace(cnpj))
        {
            var normalizedCnpj = DocumentValidator.Normalize(cnpj);
            if (!DocumentValidator.IsValid(normalizedCnpj))
                return Error.Validation("supplier.invalid_cnpj", "CNPJ is invalid.");
            cnpj = normalizedCnpj;
        }
        else
        {
            cnpj = null;
        }

        if (!string.IsNullOrWhiteSpace(phone))
        {
            phone = phone.Trim();
            if (phone.Length > 20)
                return Error.Validation("supplier.phone_too_long", "Phone must not exceed 20 characters.");
        }
        else
        {
            phone = null;
        }

        // Same Brazilian address rules as a customer's (zip code digits, UF, field limits).
        var postalAddress = PostalAddress.Create(address.ZipCode, address.Street, address.Number,
            address.Neighborhood, address.City, address.State, address.Complement, additionalInfo: null);
        if (!postalAddress.IsSuccess)
            return postalAddress.Error;

        return (name, cnpj, phone, postalAddress.Value);
    }

    public static Result<Supplier> Create(
        Guid tenantId, string name, string? cnpj, string? phone, SupplierAddress address)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("supplier.tenant_required", "Tenant identifier is required.");

        var fields = ValidateFields(name, cnpj, phone, address);
        if (!fields.IsSuccess)
            return fields.Error;

        var (n, c, p, a) = fields.Value;

        var supplier = new Supplier(Guid.NewGuid(), tenantId, n)
        {
            Cnpj = c,
            Phone = p
        };
        supplier.Apply(a);

        return supplier;
    }

    public Result Update(string name, string? cnpj, string? phone, SupplierAddress address)
    {
        var fields = ValidateFields(name, cnpj, phone, address);
        if (!fields.IsSuccess)
            return Result.Failure(fields.Error);

        var (n, c, p, a) = fields.Value;

        Name = n;
        Cnpj = c;
        Phone = p;
        Apply(a);

        return Result.Success();
    }

    public Result Activate()
    {
        if (IsActive)
            return Result.Failure(Error.Conflict("supplier.already_active", "Supplier is already active."));

        IsActive = true;
        return Result.Success();
    }

    public Result Deactivate()
    {
        if (!IsActive)
            return Result.Failure(Error.Conflict("supplier.already_inactive", "Supplier is already inactive."));

        IsActive = false;
        return Result.Success();
    }

    private void Apply(PostalAddress address)
    {
        ZipCode = address.ZipCode;
        Street = address.Street;
        Number = address.Number;
        Neighborhood = address.Neighborhood;
        City = address.City;
        State = address.State;
        Complement = address.Complement;
    }
}

/// <summary>Raw address input for <see cref="Supplier"/>; every field is optional and is validated
/// and normalized by <see cref="PostalAddress.Create"/>.</summary>
public sealed record SupplierAddress(
    string? ZipCode,
    string? Street,
    string? Number,
    string? Neighborhood,
    string? City,
    string? State,
    string? Complement);
