using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Purchases.Common;

/// <summary>One line of a purchase as the screen sends it. A variant appears at most once (074 FR-004).</summary>
public sealed record PurchaseItemInput(Guid VariantId, decimal Quantity, decimal UnitCost);

/// <summary>What a sync added to and removed from an already-tracked purchase, for explicit registration.</summary>
public sealed record PurchaseItemChanges(IReadOnlyList<PurchaseItem> Added, IReadOnlyList<PurchaseItem> Removed);

/// <summary>
/// Makes a draft's items exactly the list sent (074 FR-005): a variant already on the purchase has its
/// quantity and cost updated, a new one is added with its catalog snapshot, one left out is removed.
/// Variants are matched by id, so the screen needs no item ids.
/// </summary>
public static class PurchaseItemsSync
{
    public static async Task<Result<PurchaseItemChanges>> ApplyAsync(
        Purchase purchase, IReadOnlyList<PurchaseItemInput> inputs, IProductRepository productRepository,
        CancellationToken ct)
    {
        var duplicate = inputs.GroupBy(i => i.VariantId).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            return Error.Conflict("purchase.duplicate_variant",
                "A variant appears more than once; send it once with the total quantity.");

        var current = purchase.Items.ToDictionary(i => i.VariantId);
        var newVariantIds = inputs.Select(i => i.VariantId).Where(id => !current.ContainsKey(id)).ToList();

        var owners = await ResolveAsync(newVariantIds, productRepository, ct);
        if (owners.IsFailure)
            return owners.Error;

        var removed = new List<PurchaseItem>();
        foreach (var item in purchase.Items.Where(i => inputs.All(input => input.VariantId != i.VariantId)).ToList())
        {
            var result = purchase.RemoveItem(item.Id);
            if (result.IsFailure)
                return result.Error;
            removed.Add(result.Value);
        }

        var added = new List<PurchaseItem>();
        foreach (var input in inputs)
        {
            if (current.TryGetValue(input.VariantId, out var existing))
            {
                var updated = purchase.UpdateItem(existing.Id, input.Quantity, input.UnitCost);
                if (updated.IsFailure)
                    return updated.Error;
                continue;
            }

            var (product, variant) = owners.Value[input.VariantId];
            var snapshot = new PurchaseItemSnapshot(product.Name, variant.BuildLabel(product), variant.Sku ?? product.Sku);
            var addedItem = purchase.AddItem(product.Id, variant.Id, snapshot, input.Quantity, input.UnitCost);
            if (addedItem.IsFailure)
                return addedItem.Error;
            added.Add(addedItem.Value);
        }

        return new PurchaseItemChanges(added, removed);
    }

    /// <summary>The product and variant behind each id. A missing variant, or one of a service, refuses the save.</summary>
    private static async Task<Result<IReadOnlyDictionary<Guid, (Product Product, ProductVariant Variant)>>> ResolveAsync(
        IReadOnlyList<Guid> variantIds, IProductRepository productRepository, CancellationToken ct)
    {
        var resolved = new Dictionary<Guid, (Product Product, ProductVariant Variant)>();
        if (variantIds.Count == 0)
            return Result<IReadOnlyDictionary<Guid, (Product Product, ProductVariant Variant)>>.Success(resolved);

        var products = await productRepository.GetForPurchaseAsync(variantIds, ct);
        foreach (var product in products)
        foreach (var variant in product.Variants.Where(v => variantIds.Contains(v.Id)))
            resolved[variant.Id] = (product, variant);

        var missing = variantIds.FirstOrDefault(id => !resolved.ContainsKey(id));
        if (missing != Guid.Empty)
            return Error.NotFound("purchase.variant_not_found", $"Variant {missing} was not found.");

        var service = resolved.Values.Select(pair => pair.Product).FirstOrDefault(p => p.Type != ItemType.Product);
        if (service is not null)
            return Error.Validation("purchase.item_not_purchasable",
                $"'{service.Name}' is a service and cannot be bought.");

        return Result<IReadOnlyDictionary<Guid, (Product Product, ProductVariant Variant)>>.Success(resolved);
    }
}
