using RoyalStore.Domain.Catalog;

namespace RoyalStore.Application.UnitMeasureOptions.DTOs;

/// <param name="Code">What a product stores as its unit and the NFC-e sends (UN, KG…).</param>
/// <param name="Name">Code and name, for display.</param>
public record UnitMeasureOptionResponse(Guid Id, string Code, string Name)
{
    public static UnitMeasureOptionResponse From(UnitMeasureOption option) =>
        new(option.Id, option.Code, $"{option.Code} — {option.Name}");
}
