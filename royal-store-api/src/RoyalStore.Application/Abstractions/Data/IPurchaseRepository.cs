using RoyalStore.Application.Purchases.Queries.GetPurchases;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>The filters of the purchases list (074). Every one is optional.</summary>
public sealed record PurchasesListFilter(
    PurchaseStatus? Status = null,
    Guid? SupplierId = null,
    DateOnly? From = null,
    DateOnly? To = null);

/// <summary>One row of the purchases list, projected in the database: no aggregate is loaded.</summary>
public sealed record PurchaseListRow(
    Guid Id,
    int Number,
    DateOnly PurchaseDate,
    Guid? SupplierId,
    string? SupplierName,
    string? InvoiceNumber,
    PurchaseStatus Status,
    int ItemCount,
    decimal Total,
    DateTimeOffset? ReceivedAt);

public interface IPurchaseRepository
{
    Task AddAsync(Purchase purchase, CancellationToken ct = default);

    /// <summary>Registers an item added to an already-tracked purchase: its client-generated key would
    /// otherwise make EF take it for an existing row.</summary>
    Task AddItemAsync(PurchaseItem item, CancellationToken ct = default);

    void RemoveItem(PurchaseItem item);

    /// <summary>Tracked, with its items.</summary>
    Task<Purchase?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>The store's next purchase number: the highest so far plus one, 1 for the first.</summary>
    Task<int> GetNextNumberAsync(CancellationToken ct = default);

    /// <summary>
    /// One page of the store's purchases, newest purchase date first (then number, descending), strictly
    /// after <paramref name="after"/> (null → first page). Read-only.
    /// </summary>
    Task<IReadOnlyList<PurchaseListRow>> GetPageAsync(
        PurchasesListFilter filter, PurchasesCursor? after, int take, CancellationToken ct = default);

    void Remove(Purchase purchase);
}
