using MediatR;
using RoyalStore.Application.Suppliers.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Suppliers;

namespace RoyalStore.Application.Suppliers.Commands.UpdateSupplier;

public record UpdateSupplierCommand(
    Guid Id,
    string Name,
    string? Cnpj,
    string? Phone,
    string? ZipCode,
    string? Street,
    string? Number,
    string? Neighborhood,
    string? City,
    string? State,
    string? Complement) : IRequest<Result<SupplierResponse>>
{
    public SupplierAddress ToSupplierAddress() =>
        new(ZipCode, Street, Number, Neighborhood, City, State, Complement);
}
