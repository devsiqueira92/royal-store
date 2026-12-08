using System.Text.Json.Serialization;

namespace RoyalStore.Infrastructure.Fiscal.Focus;

/// <summary>Body of <c>POST /v2/empresas</c> and <c>PUT /v2/empresas/{id}</c>. Null fields are not sent, so an update
/// without a certificate or CSC keeps the ones Focus has.</summary>
public sealed record FocusEmpresaRequest
{
    [JsonPropertyName("nome")] public required string Nome { get; init; }
    [JsonPropertyName("nome_fantasia")] public required string NomeFantasia { get; init; }
    [JsonPropertyName("cnpj")] public required string Cnpj { get; init; }
    [JsonPropertyName("inscricao_estadual")] public required string InscricaoEstadual { get; init; }
    [JsonPropertyName("regime_tributario")] public required int RegimeTributario { get; init; }
    [JsonPropertyName("logradouro")] public required string Logradouro { get; init; }
    [JsonPropertyName("numero")] public required string Numero { get; init; }
    [JsonPropertyName("complemento")] public string? Complemento { get; init; }
    [JsonPropertyName("bairro")] public required string Bairro { get; init; }
    [JsonPropertyName("municipio")] public required string Municipio { get; init; }
    [JsonPropertyName("uf")] public required string Uf { get; init; }
    [JsonPropertyName("cep")] public required string Cep { get; init; }
    [JsonPropertyName("habilita_nfce")] public bool HabilitaNfce { get; init; } = true;
    [JsonPropertyName("habilita_nfe")] public bool HabilitaNfe { get; init; }
    [JsonPropertyName("arquivo_certificado_base64")] public string? ArquivoCertificadoBase64 { get; init; }
    [JsonPropertyName("senha_certificado")] public string? SenhaCertificado { get; init; }
    [JsonPropertyName("csc_nfce_producao")] public string? CscNfceProducao { get; init; }
    [JsonPropertyName("id_token_nfce_producao")] public int? IdTokenNfceProducao { get; init; }
    [JsonPropertyName("csc_nfce_homologacao")] public string? CscNfceHomologacao { get; init; }
    [JsonPropertyName("id_token_nfce_homologacao")] public int? IdTokenNfceHomologacao { get; init; }
}

public sealed record FocusEmpresaResponse
{
    [JsonPropertyName("id")] public System.Text.Json.JsonElement Id { get; init; }
    [JsonPropertyName("token_producao")] public string? TokenProducao { get; init; }
    [JsonPropertyName("token_homologacao")] public string? TokenHomologacao { get; init; }
    [JsonPropertyName("certificado_valido_ate")] public DateTimeOffset? CertificadoValidoAte { get; init; }
    [JsonPropertyName("codigo")] public string? Codigo { get; init; }
    [JsonPropertyName("mensagem")] public string? Mensagem { get; init; }
}
