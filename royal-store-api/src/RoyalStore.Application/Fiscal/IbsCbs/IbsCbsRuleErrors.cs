using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Fiscal.IbsCbs;

public static class IbsCbsRuleErrors
{
    public const string ConditionsIndex = "IX_IbsCbsRules_Conditions";

    public static readonly Error NotFound = Error.NotFound("ibs_cbs_rule.not_found", "IBS/CBS rule not found.");

    public static readonly Error Duplicated = Error.Conflict("ibs_cbs_rule.duplicated",
        "There is already a rule for this operation, tax profile and NCM.");
}
