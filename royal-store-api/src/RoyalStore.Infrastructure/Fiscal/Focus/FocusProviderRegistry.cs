using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Infrastructure.Fiscal.Focus;

/// <summary>Registers the store at Focus NFe (<c>/v2/empresas</c>, production host only) with the platform's account
/// token. The certificate goes in the request and nowhere else.</summary>
public sealed class FocusProviderRegistry(
    HttpClient http,
    IOptions<FocusNfeOptions> options,
    ILogger<FocusProviderRegistry> logger) : IFiscalProviderRegistry
{
    public async Task<Result<FiscalProviderLink>> RegisterAsync(FiscalIssuer issuer, FiscalCertificate? certificate,
        NfceCsc? csc, CancellationToken ct)
    {
        var isProduction = issuer.Environment == FiscalEnvironment.Production;
        var body = new FocusEmpresaRequest
        {
            Nome = issuer.LegalName,
            NomeFantasia = issuer.TradeName,
            Cnpj = issuer.Cnpj,
            InscricaoEstadual = issuer.StateRegistration,
            RegimeTributario = (int)issuer.TaxRegime,
            Logradouro = issuer.Address.Street,
            Numero = issuer.Address.Number,
            Complemento = issuer.Address.Complement,
            Bairro = issuer.Address.District,
            Municipio = issuer.Address.City,
            Uf = issuer.Address.State,
            Cep = issuer.Address.ZipCode,
            ArquivoCertificadoBase64 = certificate is null ? null : Convert.ToBase64String(certificate.Content),
            SenhaCertificado = certificate?.Password,
            CscNfceProducao = isProduction ? csc?.Code : null,
            IdTokenNfceProducao = isProduction ? csc?.TokenId : null,
            CscNfceHomologacao = isProduction ? null : csc?.Code,
            IdTokenNfceHomologacao = isProduction ? null : csc?.TokenId,
        };

        var baseUrl = options.Value.ProductionUrl.TrimEnd('/');
        using var request = issuer.ProviderCompanyId is null
            ? new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v2/empresas")
            : new HttpRequestMessage(HttpMethod.Put, $"{baseUrl}/v2/empresas/{Uri.EscapeDataString(issuer.ProviderCompanyId)}");
        request.Content = JsonContent.Create(body, options: FocusJson.Options);
        request.Headers.Authorization = FocusJson.Basic(options.Value.AccountToken);

        try
        {
            using var response = await http.SendAsync(request, ct);
            FocusEmpresaResponse? answer;
            try
            {
                answer = await response.Content.ReadFromJsonAsync<FocusEmpresaResponse>(FocusJson.Options, ct);
            }
            catch (JsonException)
            {
                answer = null;
            }

            if (!response.IsSuccessStatusCode || answer is null)
            {
                logger.LogWarning("Focus NFe refused company {Cnpj}: {Status} {Code}.", issuer.Cnpj, (int)response.StatusCode, answer?.Codigo);
                return Error.Validation("fiscal_provider.rejected",
                    answer?.Mensagem ?? $"Focus NFe refused the registration ({(int)response.StatusCode}).");
            }

            var id = answer.Id.ValueKind switch
            {
                JsonValueKind.Number => answer.Id.GetRawText(),
                JsonValueKind.String => answer.Id.GetString(),
                _ => issuer.ProviderCompanyId,
            };
            if (string.IsNullOrWhiteSpace(id))
                return Error.Validation("fiscal_provider.no_id", "Focus NFe did not return the company id.");

            return new FiscalProviderLink(id, answer.TokenProducao, answer.TokenHomologacao,
                answer.CertificadoValidoAte is { } until ? DateOnly.FromDateTime(until.Date) : null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Focus NFe unreachable registering company {Cnpj}.", issuer.Cnpj);
            return Error.Validation("fiscal_provider.unreachable", "Focus NFe is unreachable. Try again later.");
        }
    }
}
