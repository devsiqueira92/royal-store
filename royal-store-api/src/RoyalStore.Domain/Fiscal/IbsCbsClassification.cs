using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Fiscal;

/// <summary>
/// An official tax classification of IBS/CBS (<c>cClassTrib</c>) during one period. It details the rules of a
/// <see cref="IbsCbsCst"/>, whose code is its first three digits. The same <see cref="Code"/> has one row for each
/// period. Global and read-only, as the CST.
/// </summary>
public sealed class IbsCbsClassification : Entity
{
    public const int CodeLength = 6;

    public string CstCode { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    /// <summary>Official "Tipo de Alíquota" (standard, uniform, zero…), as published.</summary>
    public string? RateType { get; private set; }

    /// <summary>Percentage taken off the IBS rate (<c>pRedIBS</c>).</summary>
    public decimal IbsReduction { get; private set; }

    /// <summary>Percentage taken off the CBS rate (<c>pRedCBS</c>).</summary>
    public decimal CbsReduction { get; private set; }

    /// <summary>Article of the LC 214/2025 behind it.</summary>
    public string? LegalReference { get; private set; }

    /// <summary>JSON object with the official indicator columns: groups required (<c>ind_gTribRegular</c>…) and documents
    /// that accept it (<c>indNFe</c>, <c>indNFCe</c>…). See <see cref="IbsCbsCst.Indicators"/>.</summary>
    public string Indicators { get; private set; } = "{}";

    public DateOnly EffectiveStart { get; private set; }

    /// <summary>Last day it can be used; null while there is no end.</summary>
    public DateOnly? EffectiveEnd { get; private set; }

    private IbsCbsClassification() : base(Guid.NewGuid()) { }

    public static Result<IbsCbsClassification> Create(
        string code, string name, string description, DateOnly effectiveStart, DateOnly? effectiveEnd = null,
        decimal ibsReduction = 0m, decimal cbsReduction = 0m, string? rateType = null, string? legalReference = null,
        string indicators = "{}")
    {
        if (!IsCode(code))
            return Error.Validation("ibs_cbs_classification.code_invalid", "The cClassTrib must have 6 digits.");

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description))
            return Error.Validation("ibs_cbs_classification.text_required", "Name and description are required.");

        if (ibsReduction is < 0m or > 100m || cbsReduction is < 0m or > 100m)
            return Error.Validation("ibs_cbs_classification.reduction_out_of_range", "Reductions must be between 0 and 100.");

        if (effectiveEnd < effectiveStart)
            return Error.Validation("ibs_cbs_classification.period_invalid", "Effective end must not be before effective start.");

        return new IbsCbsClassification
        {
            CstCode = code[..IbsCbsCst.CodeLength],
            Code = code,
            Name = name.Trim(),
            Description = description.Trim(),
            RateType = rateType,
            IbsReduction = ibsReduction,
            CbsReduction = cbsReduction,
            LegalReference = legalReference,
            Indicators = indicators,
            EffectiveStart = effectiveStart,
            EffectiveEnd = effectiveEnd,
        };
    }

    public static bool IsCode(string? code) => code is { Length: CodeLength } && code.All(char.IsAsciiDigit);
}
