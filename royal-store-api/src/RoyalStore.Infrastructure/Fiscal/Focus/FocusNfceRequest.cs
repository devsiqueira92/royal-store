using System.Text.Json.Serialization;

namespace RoyalStore.Infrastructure.Fiscal.Focus;

/// <summary>Body of <c>POST /v2/nfce?ref=</c> (Focus NFe). Null fields are not sent.</summary>
public sealed record FocusNfceRequest
{
    [JsonPropertyName("cnpj_emitente")] public required string CnpjEmitente { get; init; }
    [JsonPropertyName("data_emissao")] public required DateTimeOffset DataEmissao { get; init; }
    [JsonPropertyName("natureza_operacao")] public string NaturezaOperacao { get; init; } = "Venda ao consumidor";

    /// <summary>1 presencial, 4 entrega a domicílio.</summary>
    [JsonPropertyName("presenca_comprador")] public required string PresencaComprador { get; init; }

    /// <summary>9: sem frete.</summary>
    [JsonPropertyName("modalidade_frete")] public string ModalidadeFrete { get; init; } = "9";

    /// <summary>1: operação interna.</summary>
    [JsonPropertyName("local_destino")] public string LocalDestino { get; init; } = "1";

    /// <summary>Cash given above the total. Confirm in homologation: not in the published NFC-e schema.</summary>
    [JsonPropertyName("valor_troco")] public decimal? ValorTroco { get; init; }

    [JsonPropertyName("items")] public required IReadOnlyList<FocusNfceItem> Items { get; init; }
    [JsonPropertyName("formas_pagamento")] public required IReadOnlyList<FocusNfcePayment> FormasPagamento { get; init; }
}

public sealed record FocusNfceItem
{
    [JsonPropertyName("numero_item")] public required int NumeroItem { get; init; }
    [JsonPropertyName("codigo_produto")] public required string CodigoProduto { get; init; }
    [JsonPropertyName("descricao")] public required string Descricao { get; init; }
    [JsonPropertyName("codigo_ncm")] public required string CodigoNcm { get; init; }
    [JsonPropertyName("cest")] public string? Cest { get; init; }
    [JsonPropertyName("cfop")] public required string Cfop { get; init; }
    [JsonPropertyName("unidade_comercial")] public required string UnidadeComercial { get; init; }
    [JsonPropertyName("quantidade_comercial")] public required decimal QuantidadeComercial { get; init; }
    [JsonPropertyName("valor_unitario_comercial")] public required decimal ValorUnitarioComercial { get; init; }
    [JsonPropertyName("unidade_tributavel")] public required string UnidadeTributavel { get; init; }
    [JsonPropertyName("quantidade_tributavel")] public required decimal QuantidadeTributavel { get; init; }
    [JsonPropertyName("valor_unitario_tributavel")] public required decimal ValorUnitarioTributavel { get; init; }
    [JsonPropertyName("valor_bruto")] public required decimal ValorBruto { get; init; }
    [JsonPropertyName("valor_desconto")] public decimal? ValorDesconto { get; init; }
    [JsonPropertyName("valor_outras_despesas")] public decimal? ValorOutrasDespesas { get; init; }
    [JsonPropertyName("icms_origem")] public required string IcmsOrigem { get; init; }

    /// <summary>CSOSN (Simples Nacional, MEI) or CST (normal regime): Focus has one field for both.</summary>
    [JsonPropertyName("icms_situacao_tributaria")] public required string IcmsSituacaoTributaria { get; init; }

    [JsonPropertyName("pis_situacao_tributaria")] public string? PisSituacaoTributaria { get; init; }
    [JsonPropertyName("cofins_situacao_tributaria")] public string? CofinsSituacaoTributaria { get; init; }

    // Reforma tributária (NT 2025.002-RTC).
    [JsonPropertyName("ibs_cbs_situacao_tributaria")] public string? IbsCbsSituacaoTributaria { get; init; }
    [JsonPropertyName("ibs_cbs_classificacao_tributaria")] public string? IbsCbsClassificacaoTributaria { get; init; }
}

public sealed record FocusNfcePayment
{
    /// <summary>tPag: 01 dinheiro, 03 crédito, 04 débito, 17 PIX…</summary>
    [JsonPropertyName("forma_pagamento")] public required string FormaPagamento { get; init; }
    [JsonPropertyName("valor_pagamento")] public required decimal ValorPagamento { get; init; }

    /// <summary>1 integrado (TEF), 2 não integrado (POS).</summary>
    [JsonPropertyName("tipo_integracao")] public string? TipoIntegracao { get; init; }
    [JsonPropertyName("bandeira_operadora")] public string? BandeiraOperadora { get; init; }
}

/// <summary>What <c>/v2/nfce</c> answers, on success or SEFAZ rejection. Only the fields used.</summary>
public sealed record FocusNfceResponse
{
    [JsonPropertyName("status")] public string? Status { get; init; }
    [JsonPropertyName("status_sefaz")] public string? StatusSefaz { get; init; }
    [JsonPropertyName("mensagem_sefaz")] public string? MensagemSefaz { get; init; }
    [JsonPropertyName("chave_nfe")] public string? ChaveNfe { get; init; }
    [JsonPropertyName("caminho_danfe")] public string? CaminhoDanfe { get; init; }

    // Request errors (4xx).
    [JsonPropertyName("codigo")] public string? Codigo { get; init; }
    [JsonPropertyName("mensagem")] public string? Mensagem { get; init; }
}
