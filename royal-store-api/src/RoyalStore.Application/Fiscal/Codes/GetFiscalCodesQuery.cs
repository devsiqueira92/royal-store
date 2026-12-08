using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Fiscal.Codes;

/// <summary>The official codes a tax profile or a product picks from, already narrowed to the store's regime.</summary>
/// <param name="TaxRegime">The issuer's CRT; null while the store has not set itself up as issuer, and then every
/// ICMS and PIS/COFINS code is offered.</param>
public sealed record FiscalCodesResponse(
    TaxRegime? TaxRegime,
    IReadOnlyList<FiscalCode> Cfops,
    IReadOnlyList<FiscalCode> Icms,
    IReadOnlyList<FiscalCode> PisCofins);

public sealed record GetFiscalCodesQuery : IRequest<Result<FiscalCodesResponse>>;

/// <remarks>The CFOPs are those an NFC-e accepts (<see cref="FiscalCodes.NfceCfops"/>), titled as in the official
/// table in force today. A code missing from the table keeps the built-in title; one the table ended is left out.</remarks>
public sealed class GetFiscalCodesQueryHandler(IFiscalIssuerRepository issuerRepository, ICfopRepository cfopRepository,
    TimeProvider timeProvider)
    : IRequestHandler<GetFiscalCodesQuery, Result<FiscalCodesResponse>>
{
    public async Task<Result<FiscalCodesResponse>> Handle(GetFiscalCodesQuery request, CancellationToken cancellationToken)
    {
        var regime = (await issuerRepository.GetCurrentAsync(cancellationToken))?.TaxRegime;

        return new FiscalCodesResponse(
            regime,
            await CfopsAsync(cancellationToken),
            regime is { } r ? FiscalCodes.IcmsCodesOf(r) : [.. FiscalCodes.Csosns, .. FiscalCodes.IcmsCsts],
            regime is { } p ? FiscalCodes.PisCofinsCodesOf(p) : FiscalCodes.PisCofinsOutputCsts);
    }

    private async Task<IReadOnlyList<FiscalCode>> CfopsAsync(CancellationToken cancellationToken)
    {
        var codes = FiscalCodes.NfceCfops.Select(c => c.Code).ToList();
        var inForce = await cfopRepository.GetInForceAsync(codes, FiscalDay.Of(timeProvider.GetUtcNow()), cancellationToken);
        if (inForce.Count == 0) // table not loaded yet
            return FiscalCodes.NfceCfops;

        return FiscalCodes.NfceCfops
            .Where(c => inForce.ContainsKey(c.Code))
            .Select(c => c with { Description = inForce[c.Code].Title })
            .ToList();
    }
}
