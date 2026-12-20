using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Purchases;

/// <summary>
/// One acquisition of goods by a store (074). Editable while a draft; receiving fixes it and allocates
/// freight and discount to its items. Stock and cost are changed by the application layer through
/// <see cref="Catalog.Product.ReceiveStock"/>, item by item, in the same transaction as
/// <see cref="Receive"/>: this aggregate holds no reference to the catalog.
/// </summary>
public sealed class Purchase : Entity, IAuditableEntity
{
    public const int InvoiceNumberMaxLength = 60;
    public const int NotesMaxLength = 1000;
    public const int MaxItems = 500;
    public const int QuantityDecimals = 3;
    public const int CostDecimals = 4;
    public const int MoneyDecimals = 2;

    private readonly List<PurchaseItem> _items = [];

    public Guid TenantId { get; private set; }

    /// <summary>Sequential per store, from 1 (FR-001). Assigned by the application layer.</summary>
    public int Number { get; private set; }

    public Guid? SupplierId { get; private set; }
    public DateOnly PurchaseDate { get; private set; }
    public string? InvoiceNumber { get; private set; }
    public decimal Freight { get; private set; }
    public decimal Discount { get; private set; }
    public string? Notes { get; private set; }
    public PurchaseStatus Status { get; private set; }
    public DateTimeOffset? ReceivedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public int Version { get; private set; }

    public IReadOnlyList<PurchaseItem> Items => _items.AsReadOnly();

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    /// <summary>Σ item line totals. Requires <see cref="Items"/> loaded.</summary>
    public decimal Subtotal => _items.Sum(i => i.LineTotal);

    public decimal Total => Subtotal + Freight - Discount;

    private Purchase() : base(Guid.NewGuid()) { }

    private Purchase(Guid tenantId, int number) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        Number = number;
        Status = PurchaseStatus.Draft;
    }

    // ---------------------------------------------------------------- factory and header

    public static Result<Purchase> Create(Guid tenantId, int number, Guid? supplierId, DateOnly purchaseDate,
        string? invoiceNumber, decimal freight, decimal discount, string? notes)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("purchase.tenant_required", "Tenant identifier is required.");

        if (number <= 0)
            return Error.Validation("purchase.number_invalid", "Purchase number must be greater than zero.");

        var purchase = new Purchase(tenantId, number);
        var header = purchase.ApplyHeader(supplierId, purchaseDate, invoiceNumber, freight, discount, notes);
        return header.IsSuccess ? purchase : header.Error;
    }

    public Result UpdateHeader(Guid? supplierId, DateOnly purchaseDate, string? invoiceNumber,
        decimal freight, decimal discount, string? notes)
    {
        var draft = EnsureDraft();
        if (draft.IsFailure)
            return draft;

        var result = ApplyHeader(supplierId, purchaseDate, invoiceNumber, freight, discount, notes);
        if (result.IsSuccess)
            Version++;

        return result;
    }

    private Result ApplyHeader(Guid? supplierId, DateOnly purchaseDate, string? invoiceNumber,
        decimal freight, decimal discount, string? notes)
    {
        if (supplierId == Guid.Empty)
            supplierId = null;

        if (purchaseDate == default)
            return Result.Failure(Error.Validation("purchase.date_required", "Purchase date is required."));

        invoiceNumber = Normalize(invoiceNumber);
        if (invoiceNumber is { Length: > InvoiceNumberMaxLength })
            return Result.Failure(Error.Validation("purchase.invoice_number_too_long",
                $"Invoice number must not exceed {InvoiceNumberMaxLength} characters."));

        notes = Normalize(notes);
        if (notes is { Length: > NotesMaxLength })
            return Result.Failure(Error.Validation("purchase.notes_too_long",
                $"Notes must not exceed {NotesMaxLength} characters."));

        var freightCheck = ValidateMoney(freight, "purchase.freight_invalid", "Freight");
        if (freightCheck.IsFailure)
            return freightCheck;

        var discountCheck = ValidateMoney(discount, "purchase.discount_invalid", "Discount");
        if (discountCheck.IsFailure)
            return discountCheck;

        SupplierId = supplierId;
        PurchaseDate = purchaseDate;
        InvoiceNumber = invoiceNumber;
        Freight = freight;
        Discount = discount;
        Notes = notes;
        return Result.Success();
    }

    // ---------------------------------------------------------------- items

    public Result<PurchaseItem> AddItem(Guid productId, Guid variantId, PurchaseItemSnapshot snapshot,
        decimal quantity, decimal unitCost)
    {
        var draft = EnsureDraft();
        if (draft.IsFailure)
            return draft.Error;

        if (productId == Guid.Empty || variantId == Guid.Empty)
            return Error.Validation("purchase.item_variant_required", "Each item must name a product variant.");

        if (string.IsNullOrWhiteSpace(snapshot.ProductName))
            return Error.Validation("purchase.item_name_required", "Each item must carry its product name.");

        if (_items.Count >= MaxItems)
            return Error.Validation("purchase.too_many_items", $"A purchase holds at most {MaxItems} items.");

        if (_items.Any(i => i.VariantId == variantId))
            return Error.Conflict("purchase.duplicate_variant",
                "This variant is already on the purchase; change its quantity instead.");

        var values = ValidateItemValues(quantity, unitCost);
        if (values.IsFailure)
            return values.Error;

        var item = new PurchaseItem(TenantId, Id, productId, variantId, snapshot, quantity, unitCost, _items.Count);
        _items.Add(item);
        Version++;
        return item;
    }

    public Result UpdateItem(Guid itemId, decimal quantity, decimal unitCost)
    {
        var draft = EnsureDraft();
        if (draft.IsFailure)
            return draft;

        var item = _items.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
            return Result.Failure(Error.NotFound("purchase.item_not_found", "Item not found on this purchase."));

        var values = ValidateItemValues(quantity, unitCost);
        if (values.IsFailure)
            return values;

        item.Change(quantity, unitCost);
        Version++;
        return Result.Success();
    }

    public Result<PurchaseItem> RemoveItem(Guid itemId)
    {
        var draft = EnsureDraft();
        if (draft.IsFailure)
            return draft.Error;

        var item = _items.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
            return Error.NotFound("purchase.item_not_found", "Item not found on this purchase.");

        _items.Remove(item);
        Version++;
        return item;
    }

    // ---------------------------------------------------------------- lifecycle

    /// <summary>Fixes the purchase and allocates freight and discount (FR-006, FR-007). The caller then
    /// applies each item's <see cref="PurchaseItem.LandedUnitCost"/> to its product.</summary>
    public Result Receive(DateTimeOffset receivedAt)
    {
        var draft = EnsureDraft();
        if (draft.IsFailure)
            return draft;

        if (_items.Count == 0)
            return Result.Failure(Error.Validation("purchase.no_items", "A purchase needs at least one item to be received."));

        if (Discount > Subtotal + Freight)
            return Result.Failure(Error.Validation("purchase.discount_exceeds_total",
                "The discount cannot exceed the items' value plus freight."));

        Allocate();
        Status = PurchaseStatus.Received;
        ReceivedAt = receivedAt;
        Version++;
        return Result.Success();
    }

    /// <summary>Cancels a draft or a received purchase. For a received one the caller must take its items
    /// back out of stock in the same transaction (FR-009); check <see cref="Status"/> before calling.</summary>
    public Result Cancel(DateTimeOffset cancelledAt)
    {
        if (Status == PurchaseStatus.Cancelled)
            return Result.Failure(Error.Conflict("purchase.already_cancelled", "The purchase is already cancelled."));

        Status = PurchaseStatus.Cancelled;
        CancelledAt = cancelledAt;
        Version++;
        return Result.Success();
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>
    /// Splits freight and discount by item value, or by quantity when every value is zero. Each share is
    /// rounded to cents; the cents left over go to the item with the largest weight, so the shares always
    /// add up and no share turns negative.
    /// </summary>
    private void Allocate()
    {
        var weights = _items.Select(i => i.Value).ToArray();
        if (weights.Sum() == 0m)
            weights = _items.Select(i => i.Quantity).ToArray();

        var freight = Split(Freight, weights);
        var discount = Split(Discount, weights);

        for (var i = 0; i < _items.Count; i++)
            _items[i].ApplyAllocation(freight[i], discount[i]);
    }

    private static decimal[] Split(decimal amount, decimal[] weights)
    {
        var shares = new decimal[weights.Length];
        if (amount == 0m)
            return shares;

        var total = weights.Sum();
        var largest = Array.IndexOf(weights, weights.Max());
        var allocated = 0m;

        for (var i = 0; i < weights.Length; i++)
        {
            if (i == largest)
                continue;

            shares[i] = Math.Round(amount * weights[i] / total, MoneyDecimals, MidpointRounding.AwayFromZero);
            allocated += shares[i];
        }

        shares[largest] = amount - allocated;
        return shares;
    }

    private Result EnsureDraft() =>
        Status == PurchaseStatus.Draft
            ? Result.Success()
            : Result.Failure(Error.Conflict("purchase.not_draft", "Only a draft purchase can be changed."));

    private static Result ValidateItemValues(decimal quantity, decimal unitCost)
    {
        if (quantity <= 0m)
            return Result.Failure(Error.Validation("purchase.item_quantity_invalid", "Quantity must be greater than zero."));

        if (!HasAtMostDecimals(quantity, QuantityDecimals))
            return Result.Failure(Error.Validation("purchase.item_quantity_precision",
                $"Quantity accepts at most {QuantityDecimals} decimal places."));

        if (unitCost < 0m)
            return Result.Failure(Error.Validation("purchase.item_unit_cost_negative", "Unit cost must be zero or greater."));

        if (!HasAtMostDecimals(unitCost, CostDecimals))
            return Result.Failure(Error.Validation("purchase.item_unit_cost_precision",
                $"Unit cost accepts at most {CostDecimals} decimal places."));

        return Result.Success();
    }

    private static Result ValidateMoney(decimal value, string code, string label)
    {
        if (value < 0m || !HasAtMostDecimals(value, MoneyDecimals))
            return Result.Failure(Error.Validation(code,
                $"{label} must be zero or greater, with at most {MoneyDecimals} decimal places."));

        return Result.Success();
    }

    private static bool HasAtMostDecimals(decimal value, int decimals) => decimal.Round(value, decimals) == value;

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
