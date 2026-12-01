using RoyalStore.Domain.Suppliers;

namespace RoyalStore.Application.Suppliers.DTOs;

public record SupplierResponse(
    Guid Id,
    Guid TenantId,
    string Name,
    string? Cnpj,
    string? Phone,
    string? ZipCode,
    string? Street,
    string? Number,
    string? Neighborhood,
    string? City,
    string? State,
    string? Complement,
    bool IsActive)
{
    public static SupplierResponse From(Supplier supplier) =>
        new(supplier.Id, supplier.TenantId, supplier.Name, supplier.Cnpj, supplier.Phone,
            supplier.ZipCode, supplier.Street, supplier.Number, supplier.Neighborhood, supplier.City,
            supplier.State, supplier.Complement, supplier.IsActive);
}
