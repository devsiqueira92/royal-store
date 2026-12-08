using RoyalStore.Application.Common;
using RoyalStore.Application.TaxProfileTemplates.Commands.CreateTaxProfileTemplate;
using RoyalStore.Domain.Catalog;
using RoyalStore.Infrastructure.Fiscal;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace RoyalStore.Infrastructure.Tests.Fiscal;

/// <summary>With <c>Features:Fiscal</c> off the app behaves as before NFC-e: free fiscal codes, nothing queued.</summary>
public sealed class FiscalFeatureTests
{
    private static CreateTaxProfileTemplateCommand Template(string cfop) =>
        new("Padrão", null, ItemType.Product, cfop, "102", "49", false, false);

    private static CreateTaxProfileTemplateValidator Validator(bool fiscal) =>
        new(MsOptions.Create(new FeatureOptions { Fiscal = fiscal }));

    [Fact]
    public void Off_a_code_outside_the_official_list_is_accepted()
    {
        Assert.True(Validator(fiscal: false).Validate(Template("01")).IsValid);
        Assert.False(Validator(fiscal: false).Validate(Template("51020")).IsValid);
    }

    [Fact]
    public void On_the_official_list_is_enforced()
    {
        var result = Validator(fiscal: true).Validate(Template("01"));

        Assert.Equal("fiscal.cfop_invalid", Assert.Single(result.Errors).ErrorCode);
    }

    [Fact]
    public async Task Off_the_queue_takes_nothing()
    {
        var queue = new DisabledFiscalReceiptQueue();
        await queue.QueueSaleAsync(Guid.NewGuid(), Guid.NewGuid());

        await foreach (var _ in queue.DequeueAsync(CancellationToken.None))
            Assert.Fail("Nothing should be dequeued.");
    }
}
