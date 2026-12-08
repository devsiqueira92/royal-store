using FluentValidation;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Common.Validation;

/// <summary>Format of the fiscal codes a tax profile or a product sets. Whether a code suits the store's regime is
/// checked against its issuer, not here. While <see cref="FeatureOptions.Fiscal"/> is off the official lists are not
/// enforced (the UI does not show them): a code only must not exceed four characters.</summary>
public static class FiscalCodeRules
{
    private const int LegacyMaxLength = 4;

    public static IRuleBuilderOptions<T, string?> PisCofinsCst<T>(this IRuleBuilder<T, string?> rule, FeatureOptions features) =>
        rule.Must(code => code is null || (features.Fiscal ? FiscalCodes.IsPisCofinsOutputCst(code.Trim()) : FitsLegacy(code)))
            .WithErrorCode("fiscal.pis_cofins_cst_invalid")
            .WithMessage("The PIS/COFINS CST must be one of a sale: 01 to 09, 49 or 99.");

    public static IRuleBuilderOptions<T, string?> NfceCfop<T>(this IRuleBuilder<T, string?> rule, FeatureOptions features) =>
        rule.Must(code => code is null || (features.Fiscal ? FiscalCodes.IsNfceCfop(code.Trim()) : FitsLegacy(code)))
            .WithErrorCode("fiscal.cfop_invalid")
            .WithMessage("The CFOP must be one an NFC-e accepts (e.g. 5102).");

    /// <summary>A CSOSN or a CST of ICMS: which one the regime needs is checked against the issuer.</summary>
    public static IRuleBuilderOptions<T, string?> IcmsCode<T>(this IRuleBuilder<T, string?> rule, FeatureOptions features) =>
        rule.Must(code => code is null || (features.Fiscal
                ? FiscalCodes.IsCsosn(code.Trim()) || FiscalCodes.IsIcmsCst(code.Trim())
                : FitsLegacy(code)))
            .WithErrorCode("fiscal.icms_code_invalid")
            .WithMessage("The ICMS code must be a CSOSN (e.g. 102) or a CST (e.g. 00) of the official table.");

    private static bool FitsLegacy(string code) => code.Trim().Length <= LegacyMaxLength;
}
