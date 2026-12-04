using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Fiscal;

/// <summary>
/// An official tax situation code (CST) of IBS/CBS. Global reference data, as <see cref="IbptTax"/>: no TenantId, and
/// loaded straight into the database. The application only reads it.
/// </summary>
public sealed class IbsCbsCst : Entity
{
    public const int CodeLength = 3;

    public string Code { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    /// <summary>JSON object with the official indicator columns (<c>ind_gIBSCBS</c>, <c>ind_gRed</c>…), which tell the
    /// groups the invoice needs. Not columns here, because they change from one official version to the next.</summary>
    public string Indicators { get; private set; } = "{}";

    public DateOnly EffectiveStart { get; private set; }

    /// <summary>Last day it can be used; null while there is no end.</summary>
    public DateOnly? EffectiveEnd { get; private set; }

    private IbsCbsCst() : base(Guid.NewGuid()) { }

    public static Result<IbsCbsCst> Create(
        string code, string description, DateOnly effectiveStart, DateOnly? effectiveEnd = null, string indicators = "{}")
    {
        if (code is not { Length: CodeLength } || !code.All(char.IsAsciiDigit))
            return Error.Validation("ibs_cbs_cst.code_invalid", "The CST must have 3 digits.");

        if (string.IsNullOrWhiteSpace(description))
            return Error.Validation("ibs_cbs_cst.description_required", "Description is required.");

        if (effectiveEnd < effectiveStart)
            return Error.Validation("ibs_cbs_cst.period_invalid", "Effective end must not be before effective start.");

        return new IbsCbsCst
        {
            Code = code,
            Description = description.Trim(),
            Indicators = indicators,
            EffectiveStart = effectiveStart,
            EffectiveEnd = effectiveEnd,
        };
    }
}
