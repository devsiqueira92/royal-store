using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Fiscal;
using RoyalStore.Domain.Fiscal;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Infrastructure.Fiscal.Focus;

/// <summary>
/// Issues NFC-e at Focus NFe (<c>POST /v2/nfce?ref=</c>), which answers synchronously. The reference is the sale id,
/// so a retry after a lost answer never issues twice: Focus refuses the reference, and the stored result is read back.
/// </summary>
public sealed class FocusNfeApiService(
    HttpClient http,
    IOptions<FocusNfeOptions> options,
    ILogger<FocusNfeApiService> logger) : IFiscalApiService
{
    private const string Authorized = "autorizado";
    private const string Processing = "processando_autorizacao";

    public async Task<FiscalResult> EmitInvoiceAsync(Sale sale, FiscalIssuer issuer, CancellationToken ct)
    {
        var payload = FocusNfceMapper.Map(sale, issuer, options.Value.SendIbsCbsForSimples);
        if (payload.IsFailure)
            return FiscalResult.Failure(payload.Error.Message, isDefinitive: true);

        var baseUrl = BaseUrl(issuer);
        var reference = sale.Id.ToString("N");

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v2/nfce?ref={reference}")
            {
                Content = JsonContent.Create(payload.Value, options: FocusJson.Options),
            };
            request.Headers.Authorization = FocusJson.Basic(issuer.ActiveToken!);

            using var response = await http.SendAsync(request, ct);
            var body = await ReadAsync(response, ct);

            if (response.IsSuccessStatusCode)
                return Interpret(body, baseUrl);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return FiscalResult.Failure("Focus NFe refused the store's token.", isDefinitive: false);

            if ((int)response.StatusCode >= 500 || response.StatusCode == HttpStatusCode.TooManyRequests)
                return FiscalResult.Failure($"Focus NFe unavailable ({(int)response.StatusCode}).", isDefinitive: false);

            // 4xx: the reference may already have been issued by an earlier attempt.
            var existing = await GetAsync(baseUrl, reference, issuer, ct);
            if (existing?.Status is Authorized or Processing)
                return Interpret(existing, baseUrl);

            return FiscalResult.Failure(body?.Mensagem ?? body?.MensagemSefaz ?? $"Focus NFe rejected the request ({(int)response.StatusCode}).",
                isDefinitive: true);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Focus NFe unreachable for sale {SaleId}.", sale.Id);
            return FiscalResult.Failure("Focus NFe unreachable.", isDefinitive: false);
        }
    }

    private static FiscalResult Interpret(FocusNfceResponse? body, string baseUrl) => body?.Status switch
    {
        Authorized => FiscalResult.Success(DanfeUrl(baseUrl, body.CaminhoDanfe), body.ChaveNfe),
        Processing => FiscalResult.Failure("NFC-e being authorised by the SEFAZ.", isDefinitive: false),
        // erro_autorizacao, denegado: the SEFAZ said no to this content.
        _ => FiscalResult.Failure(
            $"SEFAZ {body?.StatusSefaz}: {body?.MensagemSefaz ?? body?.Mensagem ?? "unknown answer"}", isDefinitive: true),
    };

    private async Task<FocusNfceResponse?> GetAsync(string baseUrl, string reference, FiscalIssuer issuer, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/v2/nfce/{reference}");
        request.Headers.Authorization = FocusJson.Basic(issuer.ActiveToken!);
        using var response = await http.SendAsync(request, ct);
        return response.IsSuccessStatusCode ? await ReadAsync(response, ct) : null;
    }

    private static async Task<FocusNfceResponse?> ReadAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<FocusNfceResponse>(FocusJson.Options, ct);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    private string BaseUrl(FiscalIssuer issuer) => (issuer.Environment == FiscalEnvironment.Production
        ? options.Value.ProductionUrl
        : options.Value.HomologationUrl).TrimEnd('/');

    /// <summary>Focus answers the DANFE as a path on its own host.</summary>
    private static string? DanfeUrl(string baseUrl, string? path) =>
        string.IsNullOrWhiteSpace(path) ? null
        : Uri.TryCreate(path, UriKind.Absolute, out _) ? path
        : $"{baseUrl}/{path.TrimStart('/')}";
}
