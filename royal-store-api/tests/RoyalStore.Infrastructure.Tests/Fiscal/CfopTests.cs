using RoyalStore.Application.Fiscal.Codes;
using RoyalStore.Domain.Fiscal;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Fiscal;

/// <summary>The official CFOP table titles the NFC-e codes the store picks from; it never widens them.</summary>
public sealed class CfopTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 15, 0, 0, TimeSpan.Zero);
    private readonly RoyalStoreDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private async Task AddAsync(params Cfop[] cfops)
    {
        await using var context = _database.Context(Guid.NewGuid());
        context.Cfops.AddRange(cfops);
        await context.SaveChangesAsync();
    }

    private static Cfop Row(string code, string title, DateOnly start, DateOnly? end = null) =>
        Cfop.Create(code, title, "nota", start, end).Value;

    private async Task<FiscalCodesResponse> QueryAsync()
    {
        await using var context = _database.Context(Guid.NewGuid());
        var handler = new GetFiscalCodesQueryHandler(
            new FiscalIssuerRepository(context), new CfopRepository(context), new Clock(Now));
        return (await handler.Handle(new GetFiscalCodesQuery(), CancellationToken.None)).Value;
    }

    [Fact]
    public async Task Only_codes_in_force_are_returned()
    {
        await AddAsync(
            Row("5102", "Venda antiga", new(2006, 1, 1), new(2020, 12, 31)),
            Row("5102", "Venda nova", new(2021, 1, 1)),
            Row("5101", "Futura", new(2030, 1, 1)));

        await using var context = _database.Context(Guid.NewGuid());
        var found = await new CfopRepository(context).GetInForceAsync(["5101", "5102", "5933"], new(2026, 12, 8));

        Assert.Equal("Venda nova", Assert.Single(found).Value.Title);
    }

    [Fact]
    public async Task Nfce_codes_take_the_official_title_and_other_codes_stay_out()
    {
        await AddAsync(
            Row("5102", "Venda de mercadoria adquirida ou recebida de terceiros, ou qualquer outra", new(2006, 1, 1)),
            Row("1102", "Compra para comercialização", new(2006, 1, 1)));

        var cfops = (await QueryAsync()).Cfops;

        Assert.Equal(["5102"], cfops.Select(c => c.Code));
        Assert.StartsWith("Venda de mercadoria adquirida ou recebida de terceiros, ou", cfops[0].Description);
    }

    [Fact]
    public async Task Without_the_table_the_built_in_list_is_used()
    {
        Assert.Equal(FiscalCodes.NfceCfops, (await QueryAsync()).Cfops);
    }

    [Theory]
    [InlineData("510")]
    [InlineData("51O2")]
    public void A_code_must_have_four_digits(string code) =>
        Assert.Equal("cfop.code_invalid", Cfop.Create(code, "x", "", new DateOnly(2006, 1, 1)).Error.Code);

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
