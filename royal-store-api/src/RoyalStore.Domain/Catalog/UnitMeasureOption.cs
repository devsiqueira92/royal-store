using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Catalog;

/// <summary>
/// A store-owned unit of measure usable to tag how a store's products/services are sold or
/// counted. Tenant-scoped reference data, structurally modeled on <see cref="Category"/>.
/// </summary>
public sealed class UnitMeasureOption : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string Code { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private UnitMeasureOption() : base(Guid.NewGuid()) { }

    private UnitMeasureOption(Guid id, Guid tenantId, string code, string name, string description)
        : base(id)
    {
        TenantId = tenantId;
        Code = code;
        Name = name;
        Description = description;
    }

    public static Result<UnitMeasureOption> Create(Guid tenantId, string code, string name, string description)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("unit_measure_option.tenant_required", "Tenant identifier is required.");
        
        var codeResult = NormalizeCode(code);
        if (codeResult.IsFailure)
            return codeResult.Error;

        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("unit_measure_option.name_required", "Name is required.");

        name = name.Trim();

        if (name.Length > 100)
            return Error.Validation("unit_measure_option.name_too_long", "Name must not exceed 100 characters.");

        if (string.IsNullOrWhiteSpace(description))
            return Error.Validation("unit_measure_option.description_required", "Description is required.");

        description = description.Trim();

        if (description.Length > 500)
            return Error.Validation("unit_measure_option.description_too_long", "Description must not exceed 500 characters.");

        return new UnitMeasureOption(Guid.NewGuid(), tenantId, codeResult.Value, name, description);
    }

    public Result Update(string code, string name, string description)
    {
        var codeResult = NormalizeCode(code);
        if (codeResult.IsFailure)
            return Result.Failure(codeResult.Error);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(Error.Validation("unit_measure_option.name_required", "Name is required."));

        name = name.Trim();

        if (name.Length > 100)
            return Result.Failure(Error.Validation("unit_measure_option.name_too_long", "Name must not exceed 100 characters."));

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(Error.Validation("unit_measure_option.description_required", "Description is required."));

        description = description.Trim();

        if (description.Length > 500)
            return Result.Failure(Error.Validation("unit_measure_option.description_too_long", "Description must not exceed 500 characters."));

        Code = codeResult.Value;
        Name = name;
        Description = description;
        return Result.Success();
    }

    /// <summary>The units every store starts with: what a retail catalog sells by. The store can rename,
    /// remove or add to them; products keep the code, not the row.</summary>
    public static IReadOnlyList<UnitMeasureOption> SeedDefaults(Guid tenantId) =>
    [
        Create(tenantId, "UN", "Unidade", "Item vendido por unidade.").Value,
        Create(tenantId, "PC", "Peça", "Item vendido por peça.").Value,
        Create(tenantId, "PAR", "Par", "Conjunto de duas unidades vendidas juntas.").Value,
        Create(tenantId, "CX", "Caixa", "Embalagem com várias unidades.").Value,
        Create(tenantId, "KIT", "Kit", "Conjunto de itens vendidos juntos.").Value,
        Create(tenantId, "KG", "Quilograma", "Item vendido por peso, em quilos.").Value,
        Create(tenantId, "G", "Grama", "Item vendido por peso, em gramas.").Value,
        Create(tenantId, "L", "Litro", "Item vendido por volume, em litros.").Value,
        Create(tenantId, "ML", "Mililitro", "Item vendido por volume, em mililitros.").Value,
        Create(tenantId, "M", "Metro", "Item vendido por comprimento, em metros.").Value,
        Create(tenantId, "M2", "Metro quadrado", "Item vendido por área, em metros quadrados.").Value,
    ];

    /// <summary>The code is what a product stores and the NFC-e sends (<c>uCom</c>): UN, KG, CX…</summary>
    private static Result<string> NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Error.Validation("unit_measure_option.code_required", "Code is required.");

        code = code.Trim().ToUpperInvariant();
        if (code.Length > Product.UnitOfMeasureMaxLength)
            return Error.Validation("unit_measure_option.code_too_long",
                $"Code must not exceed {Product.UnitOfMeasureMaxLength} characters.");

        return code;
    }
}
