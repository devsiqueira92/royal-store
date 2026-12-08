using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Addresses;
using RoyalStore.Domain.Common;

namespace RoyalStore.Infrastructure.Addresses;

/// <summary>Looks zip codes up at ViaCEP (<c>/ws/{cep}/json/</c>). Unknown zip codes come back as 200 with
/// <c>{"erro": true}</c> instead of an address.</summary>
public sealed class ViaCepZipCodeLookupService(
    HttpClient http,
    ILogger<ViaCepZipCodeLookupService> logger) : IZipCodeLookupService
{
    private static readonly Error NotFound = Error.NotFound("zip_code.not_found", "Zip code not found.");
    private static readonly Error Unavailable =
        Error.Unexpected("zip_code.unavailable", "Zip code lookup is unavailable.");

    public async Task<Result<ZipCodeAddress>> LookupAsync(string zipCode, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync($"ws/{Uri.EscapeDataString(zipCode)}/json/", ct);

            // ViaCEP answers 400 to malformed zip codes.
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                return Result<ZipCodeAddress>.Failure(NotFound);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("ViaCEP answered {StatusCode} for a zip code lookup.", (int)response.StatusCode);
                return Result<ZipCodeAddress>.Failure(Unavailable);
            }

            var body = await response.Content.ReadFromJsonAsync<ViaCepResponse>(ct);
            if (body is null || body.IsError)
                return Result<ZipCodeAddress>.Failure(NotFound);

            return Result<ZipCodeAddress>.Success(new ZipCodeAddress(
                ZipCode: zipCode,
                Street: body.Logradouro ?? string.Empty,
                Neighborhood: body.Bairro ?? string.Empty,
                City: body.Localidade ?? string.Empty,
                State: body.Uf ?? string.Empty,
                IbgeCode: body.Ibge ?? string.Empty));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
                                       || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning(ex, "ViaCEP zip code lookup failed.");
            return Result<ZipCodeAddress>.Failure(Unavailable);
        }
    }

    private sealed class ViaCepResponse
    {
        [JsonPropertyName("logradouro")] public string? Logradouro { get; init; }
        [JsonPropertyName("bairro")] public string? Bairro { get; init; }
        [JsonPropertyName("localidade")] public string? Localidade { get; init; }
        [JsonPropertyName("uf")] public string? Uf { get; init; }
        [JsonPropertyName("ibge")] public string? Ibge { get; init; }

        /// <summary>Has been both <c>true</c> and <c>"true"</c> over time.</summary>
        [JsonPropertyName("erro")] public JsonElement Erro { get; init; }

        public bool IsError => Erro.ValueKind is JsonValueKind.True
                               || (Erro.ValueKind is JsonValueKind.String && Erro.GetString() == "true");
    }
}
