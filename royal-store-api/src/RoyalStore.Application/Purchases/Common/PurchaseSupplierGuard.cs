using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Purchases.Common;

public static class PurchaseSupplierGuard
{
    /// <summary>
    /// The supplier's name, or null when the purchase names none. A supplier of another store is hidden by the
    /// tenant filter and refused as missing. An inactive one is refused only when newly chosen: a draft keeps the
    /// supplier it already had.
    /// </summary>
    public static async Task<Result<string?>> ResolveAsync(
        ISupplierRepository supplierRepository, Guid? supplierId, Guid? currentSupplierId, CancellationToken ct)
    {
        if (supplierId is not { } id || id == Guid.Empty)
            return Result<string?>.Success(null);

        var supplier = await supplierRepository.GetByIdAsync(id, ct);
        if (supplier is null)
            return Result<string?>.Failure(Error.NotFound("purchase.supplier_not_found", "Supplier not found."));

        if (!supplier.IsActive && id != currentSupplierId)
            return Result<string?>.Failure(Error.Validation("purchase.supplier_inactive", "The supplier is inactive."));

        return Result<string?>.Success(supplier.Name);
    }

    /// <summary>The name to show for a stored purchase's supplier, active or not.</summary>
    public static async Task<string?> NameAsync(ISupplierRepository supplierRepository, Guid? supplierId, CancellationToken ct) =>
        supplierId is { } id ? (await supplierRepository.GetByIdAsync(id, ct))?.Name : null;
}
