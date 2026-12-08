namespace RoyalStore.Domain.Fiscal;

/// <summary>A code of an official fiscal table and its description in the table's own words.</summary>
public sealed record FiscalCode(string Code, string Description);

/// <summary>
/// The official code tables a tax profile picks from. They barely change, so they live here instead of a table; check
/// them again when a Nota Técnica changes the invoice layout. Sources:
/// <list type="bullet">
/// <item>CFOP: Convênio s/nº de 1970 (CONFAZ); the ones an NFC-e accepts, in the validation rules of the MOC (Portal da NF-e).</item>
/// <item>CSOSN and CST of ICMS: the MOC's layout annex and its Notas Técnicas (Portal da NF-e, nfe.fazenda.gov.br).</item>
/// <item>CST of PIS/COFINS: tables 4.3.3 and 4.3.4 of the SPED (sped.rfb.gov.br).</item>
/// </list>
/// The CST of IBS/CBS is not here: it comes with the cClassTrib of the store's rule.
/// </summary>
public static class FiscalCodes
{
    /// <summary>The CFOPs an NFC-e accepts: sales to the consumer inside the state.</summary>
    public static readonly IReadOnlyList<FiscalCode> NfceCfops =
    [
        new("5101", "Venda de produção do estabelecimento"),
        new("5102", "Venda de mercadoria adquirida ou recebida de terceiros"),
        new("5103", "Venda de produção do estabelecimento, efetuada fora do estabelecimento"),
        new("5104", "Venda de mercadoria adquirida ou recebida de terceiros, efetuada fora do estabelecimento"),
        new("5115", "Venda de mercadoria adquirida ou recebida de terceiros, recebida anteriormente em consignação mercantil"),
        new("5405", "Venda de mercadoria adquirida ou recebida de terceiros em operação com mercadoria sujeita ao regime de substituição tributária, na condição de contribuinte substituído"),
        new("5656", "Venda de combustível ou lubrificante adquirido ou recebido de terceiros destinado a consumidor ou usuário final"),
        new("5667", "Venda de combustível ou lubrificante a consumidor ou usuário final estabelecido em outra unidade da Federação"),
        new("5933", "Prestação de serviço tributado pelo ISSQN"),
    ];

    /// <summary>CSOSN: the ICMS situation of the Simples Nacional and the MEI (CRT 1, 2 and 4).</summary>
    public static readonly IReadOnlyList<FiscalCode> Csosns =
    [
        new("101", "Tributada pelo Simples Nacional com permissão de crédito"),
        new("102", "Tributada pelo Simples Nacional sem permissão de crédito"),
        new("103", "Isenção do ICMS no Simples Nacional para faixa de receita bruta"),
        new("201", "Tributada pelo Simples Nacional com permissão de crédito e com cobrança do ICMS por substituição tributária"),
        new("202", "Tributada pelo Simples Nacional sem permissão de crédito e com cobrança do ICMS por substituição tributária"),
        new("203", "Isenção do ICMS no Simples Nacional para faixa de receita bruta e com cobrança do ICMS por substituição tributária"),
        new("300", "Imune"),
        new("400", "Não tributada pelo Simples Nacional"),
        new("500", "ICMS cobrado anteriormente por substituição tributária (substituído) ou por antecipação"),
        new("900", "Outros"),
    ];

    /// <summary>CST of ICMS: the normal regime (CRT 3).</summary>
    public static readonly IReadOnlyList<FiscalCode> IcmsCsts =
    [
        new("00", "Tributada integralmente"),
        new("02", "Tributação monofásica própria sobre combustíveis"),
        new("10", "Tributada e com cobrança do ICMS por substituição tributária"),
        new("15", "Tributação monofásica própria e com responsabilidade pela retenção sobre combustíveis"),
        new("20", "Com redução de base de cálculo"),
        new("30", "Isenta ou não tributada e com cobrança do ICMS por substituição tributária"),
        new("40", "Isenta"),
        new("41", "Não tributada"),
        new("50", "Suspensão"),
        new("51", "Diferimento"),
        new("53", "Tributação monofásica sobre combustíveis com recolhimento diferido"),
        new("60", "ICMS cobrado anteriormente por substituição tributária"),
        new("61", "Tributação monofásica sobre combustíveis cobrada anteriormente"),
        new("70", "Com redução de base de cálculo e cobrança do ICMS por substituição tributária"),
        new("90", "Outras"),
    ];

    /// <summary>The whole CST table of PIS/PASEP, as the Receita publishes it (SPED, table 4.3.3).</summary>
    public static readonly IReadOnlyList<FiscalCode> PisCsts =
    [
        new("01", "Operação Tributável com Alíquota Básica"),
        new("02", "Operação Tributável com Alíquota Diferenciada"),
        new("03", "Operação Tributável com Alíquota por Unidade de Medida de Produto"),
        new("04", "Operação Tributável Monofásica - Revenda a Alíquota Zero"),
        new("05", "Operação Tributável por Substituição Tributária"),
        new("06", "Operação Tributável a Alíquota Zero"),
        new("07", "Operação Isenta da Contribuição"),
        new("08", "Operação sem Incidência da Contribuição"),
        new("09", "Operação com Suspensão da Contribuição"),
        new("49", "Outras Operações de Saída"),
        new("50", "Operação com Direito a Crédito - Vinculada Exclusivamente a Receita Tributada no Mercado Interno"),
        new("51", "Operação com Direito a Crédito - Vinculada Exclusivamente a Receita Não Tributada no Mercado Interno"),
        new("52", "Operação com Direito a Crédito - Vinculada Exclusivamente a Receita de Exportação"),
        new("53", "Operação com Direito a Crédito - Vinculada a Receitas Tributadas e Não-Tributadas no Mercado Interno"),
        new("54", "Operação com Direito a Crédito - Vinculada a Receitas Tributadas no Mercado Interno e de Exportação"),
        new("55", "Operação com Direito a Crédito - Vinculada a Receitas Não-Tributadas no Mercado Interno e de Exportação"),
        new("56", "Operação com Direito a Crédito - Vinculada a Receitas Tributadas e Não-Tributadas no Mercado Interno, e de Exportação"),
        new("60", "Crédito Presumido - Operação de Aquisição Vinculada Exclusivamente a Receita Tributada no Mercado Interno"),
        new("61", "Crédito Presumido - Operação de Aquisição Vinculada Exclusivamente a Receita Não-Tributada no Mercado Interno"),
        new("62", "Crédito Presumido - Operação de Aquisição Vinculada Exclusivamente a Receita de Exportação"),
        new("63", "Crédito Presumido - Operação de Aquisição Vinculada a Receitas Tributadas e Não-Tributadas no Mercado Interno"),
        new("64", "Crédito Presumido - Operação de Aquisição Vinculada a Receitas Tributadas no Mercado Interno e de Exportação"),
        new("65", "Crédito Presumido - Operação de Aquisição Vinculada a Receitas Não-Tributadas no Mercado Interno e de Exportação"),
        new("66", "Crédito Presumido - Operação de Aquisição Vinculada a Receitas Tributadas e Não-Tributadas no Mercado Interno, e de Exportação"),
        new("67", "Crédito Presumido - Outras Operações"),
        new("70", "Operação de Aquisição sem Direito a Crédito"),
        new("71", "Operação de Aquisição com Isenção"),
        new("72", "Operação de Aquisição com Suspensão"),
        new("73", "Operação de Aquisição a Alíquota Zero"),
        new("74", "Operação de Aquisição sem Incidência da Contribuição"),
        new("75", "Operação de Aquisição por Substituição Tributária"),
        new("98", "Outras Operações de Entrada"),
        new("99", "Outras Operações"),
    ];

    /// <summary>The whole CST table of COFINS, as the Receita publishes it (SPED, table 4.3.4). Same codes as PIS's,
    /// so a single CST covers both on the profile; only a few descriptions differ in punctuation.</summary>
    public static readonly IReadOnlyList<FiscalCode> CofinsCsts =
    [
        new("01", "Operação Tributável com Alíquota Básica"),
        new("02", "Operação Tributável com Alíquota Diferenciada"),
        new("03", "Operação Tributável com Alíquota por Unidade de Medida de Produto"),
        new("04", "Operação Tributável Monofásica - Revenda a Alíquota Zero"),
        new("05", "Operação Tributável por Substituição Tributária"),
        new("06", "Operação Tributável a Alíquota Zero"),
        new("07", "Operação Isenta da Contribuição"),
        new("08", "Operação sem Incidência da Contribuição"),
        new("09", "Operação com Suspensão da Contribuição"),
        new("49", "Outras Operações de Saída"),
        new("50", "Operação com Direito a Crédito - Vinculada Exclusivamente a Receita Tributada no Mercado Interno"),
        new("51", "Operação com Direito a Crédito - Vinculada Exclusivamente a Receita Não-Tributada no Mercado Interno"),
        new("52", "Operação com Direito a Crédito - Vinculada Exclusivamente a Receita de Exportação"),
        new("53", "Operação com Direito a Crédito - Vinculada a Receitas Tributadas e Não-Tributadas no Mercado Interno"),
        new("54", "Operação com Direito a Crédito - Vinculada a Receitas Tributadas no Mercado Interno e de Exportação"),
        new("55", "Operação com Direito a Crédito - Vinculada a Receitas Não Tributadas no Mercado Interno e de Exportação"),
        new("56", "Operação com Direito a Crédito - Vinculada a Receitas Tributadas e Não-Tributadas no Mercado Interno e de Exportação"),
        new("60", "Crédito Presumido - Operação de Aquisição Vinculada Exclusivamente a Receita Tributada no Mercado Interno"),
        new("61", "Crédito Presumido - Operação de Aquisição Vinculada Exclusivamente a Receita Não-Tributada no Mercado Interno"),
        new("62", "Crédito Presumido - Operação de Aquisição Vinculada Exclusivamente a Receita de Exportação"),
        new("63", "Crédito Presumido - Operação de Aquisição Vinculada a Receitas Tributadas e Não-Tributadas no Mercado Interno"),
        new("64", "Crédito Presumido - Operação de Aquisição Vinculada a Receitas Tributadas no Mercado Interno e de Exportação"),
        new("65", "Crédito Presumido - Operação de Aquisição Vinculada a Receitas Não-Tributadas no Mercado Interno e de Exportação"),
        new("66", "Crédito Presumido - Operação de Aquisição Vinculada a Receitas Tributadas e Não-Tributadas no Mercado Interno e de Exportação"),
        new("67", "Crédito Presumido - Outras Operações"),
        new("70", "Operação de Aquisição sem Direito a Crédito"),
        new("71", "Operação de Aquisição com Isenção"),
        new("72", "Operação de Aquisição com Suspensão"),
        new("73", "Operação de Aquisição a Alíquota Zero"),
        new("74", "Operação de Aquisição sem Incidência da Contribuição"),
        new("75", "Operação de Aquisição por Substituição Tributária"),
        new("98", "Outras Operações de Entrada"),
        new("99", "Outras Operações"),
    ];

    /// <summary>The CSTs of PIS/COFINS a sale may carry: 01 to 49 and 99. 50 to 98 are for purchases (credits) and
    /// never go on an invoice the store issues.</summary>
    public static readonly IReadOnlyList<FiscalCode> PisCofinsOutputCsts =
        PisCsts.Where(c => int.Parse(c.Code) is < 50 or 99).ToList();

    /// <summary>PIS/COFINS CSTs that state the tax is charged on the invoice. The Simples Nacional and the MEI pay
    /// it in the DAS, so they never use them.</summary>
    public static readonly IReadOnlySet<string> PisCofinsChargedCsts = new HashSet<string> { "01", "02", "03" };

    public const int IbsCbsCstLength = 3;

    private static readonly HashSet<string> CfopSet = NfceCfops.Select(c => c.Code).ToHashSet();
    private static readonly HashSet<string> CsosnSet = Csosns.Select(c => c.Code).ToHashSet();
    private static readonly HashSet<string> IcmsCstSet = IcmsCsts.Select(c => c.Code).ToHashSet();
    private static readonly HashSet<string> PisCofinsSet = PisCofinsOutputCsts.Select(c => c.Code).ToHashSet();

    public static bool IsNfceCfop(string? code) => code is not null && CfopSet.Contains(code);
    public static bool IsCsosn(string? code) => code is not null && CsosnSet.Contains(code);
    public static bool IsIcmsCst(string? code) => code is not null && IcmsCstSet.Contains(code);
    public static bool IsPisCofinsOutputCst(string? code) => code is not null && PisCofinsSet.Contains(code);

    /// <summary>CST of IBS/CBS: three digits, e.g. 000 (full rate). Not the two-digit CST of ICMS.</summary>
    public static bool IsIbsCbsCst(string? code) =>
        code is { Length: IbsCbsCstLength } && code.All(char.IsAsciiDigit);

    /// <summary>The ICMS codes of a regime: CSOSN for the Simples and the MEI, CST for the normal regime.</summary>
    public static IReadOnlyList<FiscalCode> IcmsCodesOf(TaxRegime regime) => regime.UsesCsosn() ? Csosns : IcmsCsts;

    /// <summary>The PIS/COFINS CSTs a regime may use on a sale.</summary>
    public static IReadOnlyList<FiscalCode> PisCofinsCodesOf(TaxRegime regime) => regime.UsesCsosn()
        ? PisCofinsOutputCsts.Where(c => !PisCofinsChargedCsts.Contains(c.Code)).ToList()
        : PisCofinsOutputCsts;
}
