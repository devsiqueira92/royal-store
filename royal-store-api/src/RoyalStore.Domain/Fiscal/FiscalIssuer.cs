using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Fiscal;

/// <summary>
/// The store as issuer of NFC-e/NF-e: its company data, tax regime and link to the fiscal provider (Focus NFe).
/// One per tenant. The A1 certificate and its password are never kept here: they go straight to the provider,
/// which only returns the tokens the store then issues with.
/// </summary>
public sealed class FiscalIssuer : Entity, IAuditableEntity
{
    public const int LegalNameMaxLength = 150;
    public const int TradeNameMaxLength = 150;
    public const int StateRegistrationMaxLength = 20;
    public const int ProviderIdMaxLength = 100;
    public const int ProviderTokenMaxLength = 200;

    private const int CsosnLength = 3;
    private const int CstLength = 2;

    public Guid TenantId { get; private set; }
    public string LegalName { get; private set; } = string.Empty;
    public string TradeName { get; private set; } = string.Empty;
    public string Cnpj { get; private set; } = string.Empty;
    public string StateRegistration { get; private set; } = string.Empty;
    public BillingAddress Address { get; private set; } = null!;
    public TaxRegime TaxRegime { get; private set; }
    public FiscalEnvironment Environment { get; private set; }
    public int NfceSeries { get; private set; }

    /// <summary>Company id at the provider; null until the store is registered there.</summary>
    public string? ProviderCompanyId { get; private set; }

    /// <summary>Provider tokens of each environment. Encrypted at rest.</summary>
    public string? ProductionToken { get; private set; }
    public string? HomologationToken { get; private set; }

    public DateOnly? CertificateExpiresOn { get; private set; }

    /// <summary>Whether NFC-e can be issued: registered at the provider, with a token for the current environment.</summary>
    public bool CanIssue => ActiveToken is not null;

    public string? ActiveToken => Environment == FiscalEnvironment.Production ? ProductionToken : HomologationToken;

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private FiscalIssuer() : base(Guid.NewGuid()) { }

    public static Result<FiscalIssuer> Create(Guid tenantId, string legalName, string? tradeName, string cnpj,
        string stateRegistration, BillingAddress address, TaxRegime taxRegime, FiscalEnvironment environment,
        int nfceSeries)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("fiscal_issuer.tenant_required", "Tenant identifier is required.");

        var issuer = new FiscalIssuer { TenantId = tenantId };
        var update = issuer.Update(legalName, tradeName, cnpj, stateRegistration, address, taxRegime, environment, nfceSeries);
        return update.IsSuccess ? issuer : update.Error;
    }

    public Result Update(string legalName, string? tradeName, string cnpj, string stateRegistration,
        BillingAddress address, TaxRegime taxRegime, FiscalEnvironment environment, int nfceSeries)
    {
        legalName = legalName?.Trim() ?? string.Empty;
        if (legalName.Length is 0 or > LegalNameMaxLength)
            return Result.Failure(Error.Validation("fiscal_issuer.legal_name_invalid",
                $"Legal name is required and must not exceed {LegalNameMaxLength} characters."));

        tradeName = string.IsNullOrWhiteSpace(tradeName) ? legalName : tradeName.Trim();
        if (tradeName.Length > TradeNameMaxLength)
            return Result.Failure(Error.Validation("fiscal_issuer.trade_name_too_long",
                $"Trade name must not exceed {TradeNameMaxLength} characters."));

        var normalizedCnpj = CnpjValidator.Normalize(cnpj ?? string.Empty);
        if (!CnpjValidator.IsValid(normalizedCnpj))
            return Result.Failure(Error.Validation("fiscal_issuer.invalid_cnpj", "CNPJ is invalid."));

        // An NFC-e issuer is an ICMS taxpayer: "ISENTO" is not accepted here.
        var registration = string.Concat((stateRegistration ?? string.Empty).Where(char.IsAsciiDigit));
        if (registration.Length is 0 or > StateRegistrationMaxLength)
            return Result.Failure(Error.Validation("fiscal_issuer.invalid_state_registration",
                "State registration is required for issuing NFC-e."));

        if (address is null)
            return Result.Failure(Error.Validation("fiscal_issuer.address_required", "Address is required."));

        if (!Enum.IsDefined(taxRegime))
            return Result.Failure(Error.Validation("fiscal_issuer.tax_regime_invalid", "The tax regime (CRT) is not recognised."));

        if (!Enum.IsDefined(environment))
            return Result.Failure(Error.Validation("fiscal_issuer.environment_invalid", "The environment is not recognised."));

        if (nfceSeries is < 1 or > 889)
            return Result.Failure(Error.Validation("fiscal_issuer.series_invalid", "The NFC-e series must be from 1 to 889."));

        LegalName = legalName;
        TradeName = tradeName;
        Cnpj = normalizedCnpj;
        StateRegistration = registration;
        Address = address;
        TaxRegime = taxRegime;
        Environment = environment;
        NfceSeries = nfceSeries;
        return Result.Success();
    }

    /// <summary>Records the registration at the provider. A token left null keeps the one already known.</summary>
    public Result LinkProvider(string companyId, string? productionToken, string? homologationToken,
        DateOnly? certificateExpiresOn)
    {
        if (string.IsNullOrWhiteSpace(companyId) || companyId.Length > ProviderIdMaxLength)
            return Result.Failure(Error.Validation("fiscal_issuer.provider_id_invalid", "The provider company id is invalid."));

        ProviderCompanyId = companyId.Trim();
        ProductionToken = string.IsNullOrWhiteSpace(productionToken) ? ProductionToken : productionToken.Trim();
        HomologationToken = string.IsNullOrWhiteSpace(homologationToken) ? HomologationToken : homologationToken.Trim();
        CertificateExpiresOn = certificateExpiresOn ?? CertificateExpiresOn;
        return Result.Success();
    }

    /// <summary>The ICMS situation goes out in a single field (<c>icms_situacao_tributaria</c>), so it must belong to
    /// the table of the regime: a CSOSN for Simples Nacional and MEI, a CST for the normal regime.</summary>
    public Result ValidateIcmsSituation(string? code)
    {
        var usesCsosn = TaxRegime.UsesCsosn();
        var valid = usesCsosn ? FiscalCodes.IsCsosn(code) : FiscalCodes.IsIcmsCst(code);
        if (valid)
            return Result.Success();

        return Result.Failure(Error.Validation("fiscal_issuer.icms_situation_mismatch", usesCsosn
            ? $"ICMS '{code}' is not a CSOSN ({CsosnLength} digits, e.g. 102); the store's regime ({TaxRegime}) requires one."
            : $"ICMS '{code}' is not a CST ({CstLength} digits, e.g. 00); the normal regime requires one."));
    }

    /// <summary>The PIS/COFINS CST must be one of an outgoing operation, and not one that charges the tax on the
    /// invoice when the store pays it in the DAS (Simples Nacional, MEI).</summary>
    public Result ValidatePisCofinsSituation(string? code)
    {
        if (!FiscalCodes.IsPisCofinsOutputCst(code))
            return Result.Failure(Error.Validation("fiscal_issuer.pis_cofins_situation_invalid",
                $"PIS/COFINS CST '{code}' is not one of a sale (01 to 09, 49 or 99)."));

        if (TaxRegime.UsesCsosn() && FiscalCodes.PisCofinsChargedCsts.Contains(code!))
            return Result.Failure(Error.Validation("fiscal_issuer.pis_cofins_situation_mismatch",
                $"PIS/COFINS CST '{code}' charges the tax on the invoice; the store's regime ({TaxRegime}) pays it in the DAS (use 49, or 04 to 09 for a specific case)."));

        return Result.Success();
    }

    /// <summary>Checks the codes a tax profile sets against this issuer's regime. A code the profile leaves empty is
    /// not checked: the product sets it.</summary>
    public Result ValidateTaxProfile(string? icmsCst, string? pisCofinsCst)
    {
        if (icmsCst is not null && ValidateIcmsSituation(icmsCst) is { IsFailure: true } icms)
            return icms;

        if (pisCofinsCst is not null && ValidatePisCofinsSituation(pisCofinsCst) is { IsFailure: true } pisCofins)
            return pisCofins;

        return Result.Success();
    }
}
