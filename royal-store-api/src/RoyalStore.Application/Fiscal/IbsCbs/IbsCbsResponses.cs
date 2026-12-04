using System.Text.Json;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Fiscal.IbsCbs;

/// <param name="Indicators">Keyed by the official column names.</param>
public sealed record IbsCbsCstResponse(
    string Code, string Description, JsonElement Indicators, DateOnly EffectiveStart, DateOnly? EffectiveEnd)
{
    public static IbsCbsCstResponse From(IbsCbsCst cst) => new(
        cst.Code, cst.Description, JsonElement.Parse(cst.Indicators), cst.EffectiveStart, cst.EffectiveEnd);
}

/// <param name="Code">The <c>cClassTrib</c>.</param>
/// <param name="Indicators">Keyed by the official column names.</param>
public sealed record IbsCbsClassificationResponse(
    string Code, string CstCode, string Name, string Description, string? RateType, decimal IbsReduction,
    decimal CbsReduction, string? LegalReference, JsonElement Indicators, DateOnly EffectiveStart, DateOnly? EffectiveEnd)
{
    public static IbsCbsClassificationResponse From(IbsCbsClassification c) => new(
        c.Code, c.CstCode, c.Name, c.Description, c.RateType, c.IbsReduction, c.CbsReduction, c.LegalReference,
        JsonElement.Parse(c.Indicators), c.EffectiveStart, c.EffectiveEnd);
}

/// <param name="Operation">Name of a <see cref="FiscalOperation"/>, in camelCase.</param>
/// <param name="TaxProfileTemplateId">Null: any.</param>
/// <param name="NcmPrefix">Null: any.</param>
public sealed record IbsCbsRuleResponse(
    Guid Id, string Operation, Guid? TaxProfileTemplateId, string? NcmPrefix, string ClassificationCode)
{
    public static IbsCbsRuleResponse From(IbsCbsRule rule) => new(
        rule.Id, ApiNames.Of(rule.Operation), rule.TaxProfileTemplateId, rule.NcmPrefix, rule.ClassificationCode);
}
