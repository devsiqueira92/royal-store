using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Fiscal.Issuer;

/// <summary>The store as NFC-e issuer. Never carries the certificate or the tokens back.</summary>
public sealed record FiscalIssuerResponse(
    string LegalName,
    string TradeName,
    string Cnpj,
    string StateRegistration,
    BillingAddressDto Address,
    TaxRegime TaxRegime,
    FiscalEnvironment Environment,
    int NfceSeries,
    bool RegisteredAtProvider,
    bool CanIssue,
    DateOnly? CertificateExpiresOn)
{
    public static FiscalIssuerResponse From(FiscalIssuer issuer) => new(
        issuer.LegalName, issuer.TradeName, issuer.Cnpj, issuer.StateRegistration,
        new BillingAddressDto(issuer.Address.ZipCode, issuer.Address.Street, issuer.Address.Number,
            issuer.Address.Complement, issuer.Address.District, issuer.Address.City, issuer.Address.State),
        issuer.TaxRegime, issuer.Environment, issuer.NfceSeries, issuer.ProviderCompanyId is not null,
        issuer.CanIssue, issuer.CertificateExpiresOn);
}

/// <summary>Null while the store has not set itself up as issuer.</summary>
public sealed record GetFiscalIssuerQuery : IRequest<Result<FiscalIssuerResponse?>>;

/// <summary>
/// Creates or replaces the store's issuer data and registers it at the fiscal provider. The certificate (base64 of
/// the .pfx) and the CSC are optional on updates: left out, the provider keeps the ones it has.
/// </summary>
public sealed record SaveFiscalIssuerCommand(
    string LegalName,
    string? TradeName,
    string Cnpj,
    string StateRegistration,
    BillingAddressDto Address,
    TaxRegime TaxRegime,
    FiscalEnvironment Environment,
    int NfceSeries,
    string? CertificateBase64,
    string? CertificatePassword,
    string? Csc,
    int? CscId) : IRequest<Result<FiscalIssuerResponse>>;

public sealed class SaveFiscalIssuerValidator : AbstractValidator<SaveFiscalIssuerCommand>
{
    public SaveFiscalIssuerValidator()
    {
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(FiscalIssuer.LegalNameMaxLength)
            .WithErrorCode("fiscal_issuer.legal_name_invalid");
        RuleFor(x => x.Cnpj).Must(c => CnpjValidator.IsValid(c ?? string.Empty))
            .WithErrorCode("fiscal_issuer.invalid_cnpj").WithMessage("CNPJ is invalid.");
        RuleFor(x => x.StateRegistration).NotEmpty().WithErrorCode("fiscal_issuer.invalid_state_registration");
        RuleFor(x => x.Address).NotNull().WithErrorCode("fiscal_issuer.address_required");
        RuleFor(x => x.TaxRegime).IsInEnum().WithErrorCode("fiscal_issuer.tax_regime_invalid");
        RuleFor(x => x.Environment).IsInEnum().WithErrorCode("fiscal_issuer.environment_invalid");

        RuleFor(x => x.CertificatePassword).NotEmpty()
            .When(x => !string.IsNullOrEmpty(x.CertificateBase64))
            .WithErrorCode("fiscal_issuer.certificate_password_required")
            .WithMessage("The certificate password is required with the certificate.");
        RuleFor(x => x.CertificateBase64)
            .Must(BeBase64).When(x => !string.IsNullOrEmpty(x.CertificateBase64))
            .WithErrorCode("fiscal_issuer.certificate_invalid").WithMessage("The certificate must be a base64 .pfx file.");

        RuleFor(x => x.CscId).NotNull().GreaterThan(0)
            .When(x => !string.IsNullOrWhiteSpace(x.Csc))
            .WithErrorCode("fiscal_issuer.csc_id_required").WithMessage("The CSC id is required with the CSC.");
    }

    private static bool BeBase64(string? value) =>
        value is not null && Convert.TryFromBase64String(value, new byte[value.Length], out _);
}

public sealed class FiscalIssuerRequestsHandler(
    IFiscalIssuerRepository repository,
    IFiscalProviderRegistry providerRegistry,
    ITenantAddonAccess addonAccess,
    ITenantContext tenantContext,
    IUnitOfWork unitOfWork,
    ILogger<FiscalIssuerRequestsHandler> logger)
    : IRequestHandler<GetFiscalIssuerQuery, Result<FiscalIssuerResponse?>>,
        IRequestHandler<SaveFiscalIssuerCommand, Result<FiscalIssuerResponse>>
{
    public async Task<Result<FiscalIssuerResponse?>> Handle(GetFiscalIssuerQuery request, CancellationToken ct)
    {
        var issuer = await repository.GetCurrentAsync(ct);
        return Result<FiscalIssuerResponse?>.Success(issuer is null ? null : FiscalIssuerResponse.From(issuer));
    }

    public async Task<Result<FiscalIssuerResponse>> Handle(SaveFiscalIssuerCommand command, CancellationToken ct)
    {
        // Registering at the provider is part of issuing: only with the module.
        if (!await addonAccess.HasAsync(AddonCodes.FiscalIssuing, ct))
            return FiscalErrors.ModuleInactive;

        var a = command.Address;
        var address = BillingAddress.Create(a.ZipCode, a.Street, a.Number, a.Complement, a.District, a.City, a.State);
        if (address.IsFailure)
            return address.Error;

        var issuer = await repository.GetCurrentAsync(ct);
        var isNew = issuer is null;
        if (issuer is null)
        {
            var created = FiscalIssuer.Create(tenantContext.TenantId, command.LegalName, command.TradeName, command.Cnpj,
                command.StateRegistration, address.Value, command.TaxRegime, command.Environment, command.NfceSeries);
            if (created.IsFailure)
                return created.Error;
            issuer = created.Value;
        }
        else
        {
            var updated = issuer.Update(command.LegalName, command.TradeName, command.Cnpj, command.StateRegistration,
                address.Value, command.TaxRegime, command.Environment, command.NfceSeries);
            if (updated.IsFailure)
                return updated.Error;
        }

        if (isNew && string.IsNullOrEmpty(command.CertificateBase64))
            return Error.Validation("fiscal_issuer.certificate_required", "The A1 certificate is required on the first setup.");

        var certificate = string.IsNullOrEmpty(command.CertificateBase64)
            ? null
            : new FiscalCertificate(Convert.FromBase64String(command.CertificateBase64), command.CertificatePassword!);
        var csc = string.IsNullOrWhiteSpace(command.Csc) ? null : new NfceCsc(command.Csc.Trim(), command.CscId!.Value);

        // The provider is told first: if it refuses (bad certificate, wrong password), nothing is saved.
        var link = await providerRegistry.RegisterAsync(issuer, certificate, csc, ct);
        if (link.IsFailure)
            return link.Error;

        var linked = issuer.LinkProvider(link.Value.CompanyId, link.Value.ProductionToken, link.Value.HomologationToken,
            link.Value.CertificateExpiresOn);
        if (linked.IsFailure)
            return linked.Error;

        if (isNew)
            await repository.AddAsync(issuer, ct);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Fiscal issuer {FiscalIssuerId} {Operation} for tenant {TenantId}.",
            issuer.Id, isNew ? "created" : "updated", tenantContext.TenantId);

        return FiscalIssuerResponse.From(issuer);
    }
}
