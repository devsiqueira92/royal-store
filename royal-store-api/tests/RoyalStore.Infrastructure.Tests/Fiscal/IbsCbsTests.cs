using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Fiscal;
using RoyalStore.Application.Fiscal.IbsCbs;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Fiscal;
using RoyalStore.Infrastructure.Persistence;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Fiscal;

/// <summary>The official tables by date, and the store's rules that choose a cClassTrib (072).</summary>
public sealed class IbsCbsTests : IDisposable
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly Today = new(2026, 12, 4);

    // Not shared: the official tables are global, so each test loads its own.
    private readonly RoyalStoreDatabase _database = new();
    private readonly Guid _tenant = Guid.NewGuid();

    public void Dispose() => _database.Dispose();

    private static IbsCbsClassification Row(string code, DateOnly start, DateOnly? end = null, decimal reduction = 0m) =>
        IbsCbsClassification.Create(code, code, "Texto", start, end, reduction, reduction).Value;

    private async Task LoadAsync(params IbsCbsClassification[] rows)
    {
        await using var context = _database.Context(_tenant);
        context.IbsCbsCsts.AddRange(rows.Select(r => r.CstCode).Distinct().Select(c => IbsCbsCst.Create(c, c, Start).Value));
        context.IbsCbsClassifications.AddRange(rows);
        await context.SaveChangesAsync();
    }

    private async Task<Guid> ProfileAsync(Guid tenant)
    {
        var profile = TaxProfileTemplate.Create(tenant, "Perfil", null, ItemType.Product, null, null, null, null, false, false).Value;
        await using var context = _database.Context(tenant);
        context.TaxProfileTemplates.Add(profile);
        await context.SaveChangesAsync();
        return profile.Id;
    }

    private IbsCbsRuleRequestsHandler Rules(RoyalStoreContext context) => new(
        new IbsCbsRepository(context), new TaxProfileTemplateRepository(context), context,
        new RoyalStoreDatabase.UniqueDetector("IbsCbsRules.TenantId, IbsCbsRules.Operation"),
        Fake<ISecurityAuditService>(), Fake<ITenantContext>(("get_TenantId", _ => _tenant)), Fake<ICurrentUserService>(),
        new Clock());

    /// <summary>The error code, or null when it was stored.</summary>
    private async Task<string?> CreateAsync(string operation, Guid? profile, string? ncm, string code)
    {
        await using var context = _database.Context(_tenant);
        var result = await Rules(context).Handle(new CreateIbsCbsRuleCommand(operation, profile, ncm, code), default);
        return result.IsSuccess ? null : result.Error.Code;
    }

    private static IbsCbsRule Rule(string code, string? ncm = null, Guid? profile = null,
        FiscalOperation operation = FiscalOperation.Sale) =>
        IbsCbsRule.Create(Guid.NewGuid(), operation, profile, ncm, code).Value;

    [Fact]
    public void The_most_specific_rule_of_the_operation_wins()
    {
        var profile = Guid.NewGuid();
        IbsCbsRule[] rules =
        [
            Rule("000001"), Rule("000002", profile: profile), Rule("200001", "10"), Rule("200002", "1006"),
            Rule("200003", "1006", profile), Rule("410001", operation: FiscalOperation.Gift),
        ];

        string? Code(FiscalOperation operation, Guid profileId, string? ncm) =>
            IbsCbsRule.MostSpecific(rules, operation, profileId, ncm)?.ClassificationCode;

        Assert.Equal("000001", Code(FiscalOperation.Sale, Guid.NewGuid(), "61091000"));
        Assert.Equal("000002", Code(FiscalOperation.Sale, profile, "61091000"));
        Assert.Equal("200001", Code(FiscalOperation.Sale, profile, "10010000"));
        Assert.Equal("200002", Code(FiscalOperation.Sale, Guid.NewGuid(), "10063021"));
        Assert.Equal("200003", Code(FiscalOperation.Sale, profile, "10063021"));
        Assert.Equal("000001", Code(FiscalOperation.Sale, Guid.NewGuid(), null)); // a service
        Assert.Equal("410001", Code(FiscalOperation.Gift, profile, "10063021"));
        Assert.Null(Code(FiscalOperation.Transfer, profile, "10063021"));
    }

    [Theory]
    [InlineData("1", "000001", "ibs_cbs_rule.ncm_invalid")]
    [InlineData("610910001", "000001", "ibs_cbs_rule.ncm_invalid")]
    [InlineData("61AB", "000001", "ibs_cbs_rule.ncm_invalid")]
    [InlineData(null, "00001", "ibs_cbs_rule.classification_invalid")]
    public void Malformed_codes_are_refused(string? ncm, string code, string error) =>
        Assert.Equal(error, IbsCbsRule.Create(_tenant, FiscalOperation.Sale, null, ncm, code).Error.Code);

    [Fact]
    public async Task Each_day_has_the_row_in_force_on_it()
    {
        // Small reductions: SQLite keeps decimals as text, and its check would compare "60.0" with "100" as such.
        await LoadAsync(
            Row("000001", Start),
            Row("200001", Start, new DateOnly(2026, 6, 30), 10m), // replaced on the next day
            Row("200001", new DateOnly(2026, 7, 1), reduction: 1m),
            Row("220001", Start, new DateOnly(2026, 6, 30)), // ended
            Row("410001", Start), // replaced without being closed
            Row("410001", new DateOnly(2026, 7, 1), reduction: 10m),
            Row("550001", new DateOnly(2027, 1, 1))); // not yet

        await using var context = _database.Context(_tenant);
        var repository = new IbsCbsRepository(context);

        async Task<IEnumerable<(string, decimal)>> On(DateOnly day) =>
            (await repository.GetClassificationsAsync(day)).Select(c => (c.Code, c.IbsReduction));

        Assert.Equal([("000001", 0m), ("200001", 10m), ("220001", 0m), ("410001", 0m)], await On(new DateOnly(2026, 6, 30)));
        Assert.Equal([("000001", 0m), ("200001", 1m), ("410001", 10m)], await On(new DateOnly(2026, 7, 1)));
        Assert.Equal(["200001"], (await repository.GetClassificationsAsync(Today, "200")).Select(c => c.Code));
        Assert.Equal(["200001"], (await repository.GetClassificationsByCodeAsync(["200001", "220001"], Today)).Keys);
        Assert.Empty(await repository.GetCstsAsync(new DateOnly(2025, 12, 31)));
    }

    [Fact]
    public async Task The_database_refuses_a_classification_outside_its_cst()
    {
        await LoadAsync(Row("000001", Start));
        await using var context = _database.Context(_tenant);

        await Assert.ThrowsAnyAsync<Exception>(() => context.Database.ExecuteSqlRawAsync(
            "UPDATE \"IbsCbsClassifications\" SET \"Code\" = '200001'"));

        context.IbsCbsClassifications.Add(Row("999001", Start)); // a CST that does not exist
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Only_rules_that_can_be_applied_are_stored()
    {
        await LoadAsync(Row("000001", Start), Row("220001", Start, new DateOnly(2026, 6, 30)), Row("550001", new DateOnly(2027, 1, 1)));
        var profile = await ProfileAsync(_tenant);
        var foreignProfile = await ProfileAsync(Guid.NewGuid());

        Assert.Null(await CreateAsync("sale", profile, "6109.10.00", "000001"));
        Assert.Equal("ibs_cbs_rule.duplicated", await CreateAsync("sale", profile, "61091000", "000001"));
        Assert.Null(await CreateAsync("saleReturn", profile, "61091000", "550001")); // starts next year
        Assert.Equal("ibs_cbs_rule.classification_not_in_force", await CreateAsync("sale", null, "62", "220001"));
        Assert.Equal("ibs_cbs_rule.classification_not_in_force", await CreateAsync("sale", null, "62", "999999"));
        Assert.Equal("ibs_cbs_rule.tax_profile_not_found", await CreateAsync("sale", foreignProfile, null, "000001"));
        Assert.Equal("ibs_cbs_rule.operation_invalid", await CreateAsync("export", null, null, "000001"));

        await using var context = _database.Context(_tenant);
        Assert.Equal(["61091000", "61091000"], await context.IbsCbsRules.Select(r => r.NcmPrefix).ToListAsync());
    }

    [Fact]
    public async Task A_store_changes_only_its_own_rules()
    {
        await LoadAsync(Row("000001", Start));
        await CreateAsync("sale", null, null, "000001");

        await using var mine = _database.Context(_tenant);
        await using var others = _database.Context(Guid.NewGuid());
        var id = (await mine.IbsCbsRules.SingleAsync()).Id;

        Assert.Empty((await Rules(others).Handle(new GetIbsCbsRulesQuery(), default)).Value);
        Assert.Equal("ibs_cbs_rule.not_found", (await Rules(others).Handle(new DeleteIbsCbsRuleCommand(id), default)).Error.Code);

        var updated = await Rules(mine).Handle(new UpdateIbsCbsRuleCommand(id, "gift", null, "22", "000001"), default);
        Assert.Equal(new IbsCbsRuleResponse(id, "gift", null, "22", "000001"), updated.Value);
        Assert.True((await Rules(mine).Handle(new DeleteIbsCbsRuleCommand(id), default)).IsSuccess);
        Assert.Empty(await mine.IbsCbsRules.ToListAsync());
    }

    [Fact]
    public void The_fiscal_day_is_the_brazilian_one()
    {
        Assert.Equal(new DateOnly(2026, 12, 31), FiscalDay.Of(new DateTimeOffset(2027, 1, 1, 2, 59, 0, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2027, 1, 1), FiscalDay.Of(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero)));
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 4, 15, 0, 0, TimeSpan.Zero);
    }
}
