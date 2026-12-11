using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Fiscal;

/// <summary>
/// Which <c>cClassTrib</c> a store uses in an <see cref="Operation"/>. It is never about one product: it covers everything
/// or, when they are set, only a tax profile and the NCMs that start with <see cref="NcmPrefix"/>.
/// </summary>
/// <remarks>Keeps the code, not the row of the classification: the row in force is looked up on the day of each
/// operation, so a new period of the official table needs no change here.</remarks>
public sealed class IbsCbsRule : Entity, IAuditableEntity
{
    public const int NcmLength = 8;
    private const int NcmPrefixMinLength = 2;

    public Guid TenantId { get; private set; }
    public FiscalOperation Operation { get; private set; }

    /// <summary>Null: whatever the tax profile.</summary>
    public Guid? TaxProfileTemplateId { get; private set; }

    /// <summary>2 to 8 digits: a chapter, a heading or the whole NCM. Null: whatever the NCM.</summary>
    public string? NcmPrefix { get; private set; }

    public string ClassificationCode { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private IbsCbsRule() : base(Guid.NewGuid()) { }

    public static Result<IbsCbsRule> Create(Guid tenantId, FiscalOperation operation, Guid? taxProfileTemplateId,
        string? ncmPrefix, string classificationCode)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("ibs_cbs_rule.tenant_required", "Tenant identifier is required.");

        var rule = new IbsCbsRule { TenantId = tenantId };
        var updated = rule.Update(operation, taxProfileTemplateId, ncmPrefix, classificationCode);
        return updated.IsFailure ? updated.Error : rule;
    }

    public Result Update(
        FiscalOperation operation, Guid? taxProfileTemplateId, string? ncmPrefix, string classificationCode)
    {
        if (!Enum.IsDefined(operation))
            return Result.Failure(Error.Validation("ibs_cbs_rule.operation_invalid", "The operation is not recognised."));

        // Accepts the usual "6109.10.00".
        var ncm = string.IsNullOrWhiteSpace(ncmPrefix) ? null : ncmPrefix.Trim().Replace(".", string.Empty);
        if (ncm is not null && (ncm.Length is < NcmPrefixMinLength or > NcmLength || !ncm.All(char.IsAsciiDigit)))
            return Result.Failure(Error.Validation("ibs_cbs_rule.ncm_invalid", "The NCM must have from 2 to 8 digits."));

        if (!IbsCbsClassification.IsCode(classificationCode))
            return Result.Failure(Error.Validation("ibs_cbs_rule.classification_invalid", "The cClassTrib must have 6 digits."));

        Operation = operation;
        TaxProfileTemplateId = taxProfileTemplateId;
        NcmPrefix = ncm;
        ClassificationCode = classificationCode;
        return Result.Success();
    }

    /// <summary>The rule that applies, or null. The longest NCM wins, because the legal benefits are granted by NCM; with
    /// the same NCM, the one made for the tax profile does. A store has no two rules with the same conditions, so there
    /// is always one answer.</summary>
    public static IbsCbsRule? MostSpecific(
        IEnumerable<IbsCbsRule> rules, FiscalOperation operation, Guid? taxProfileTemplateId, string? ncm) =>
        rules
            .Where(r => r.Operation == operation
                && (r.TaxProfileTemplateId is null || r.TaxProfileTemplateId == taxProfileTemplateId)
                && (r.NcmPrefix is null || ncm?.StartsWith(r.NcmPrefix, StringComparison.Ordinal) == true))
            .OrderByDescending(r => r.NcmPrefix?.Length ?? 0)
            .ThenByDescending(r => r.TaxProfileTemplateId is not null)
            .FirstOrDefault();
}
