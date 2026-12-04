using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Infrastructure.Accounts;
using RoyalStore.Infrastructure.Persistence;
using RoyalStore.Infrastructure.Tests.Security;

namespace RoyalStore.Infrastructure.Tests.Accounts;

/// <summary>Pins the tenant purge order against the real Npgsql model (no database needed).</summary>
public sealed class TenantPurgePlanTests
{
    private static readonly IModel Model = new RoyalStoreContext(
        new DbContextOptionsBuilder<RoyalStoreContext>().UseNpgsql("Host=unused").Options,
        new EmptyTenant(),
        TestKeys.Service()).Model;

    private sealed class EmptyTenant : ITenantContext
    {
        public Guid TenantId => Guid.Empty;
    }

    private static readonly IReadOnlyList<PurgeTable> Plan = TenantPurgePlan.Build(Model);

    private static int IndexOf(string table) => Plan.ToList().FindIndex(t => t.Table == table);

    [Fact]
    public void Erasure_record_and_tenant_row_are_never_in_the_plan()
    {
        Assert.Equal(-1, IndexOf("AccountDeletionRequests"));
        Assert.Equal(-1, IndexOf("Tenants"));
    }

    [Fact]
    public void Every_table_appears_once()
    {
        Assert.Equal(Plan.Count, Plan.Select(t => t.QualifiedName).Distinct().Count());
    }

    [Theory]
    [InlineData("SaleItems", "Sales")]
    [InlineData("SalePayments", "Sales")]
    [InlineData("Sales", "Customers")]
    [InlineData("Sales", "AspNetUsers")]
    [InlineData("UserSessions", "AspNetUsers")]
    [InlineData("Profiles", "AspNetUsers")]
    [InlineData("ExpensePayments", "Expenses")]
    [InlineData("PaymentFees", "Payments")]
    [InlineData("SalePaymentFees", "SalePayments")]
    [InlineData("NotificationDeliveries", "Notifications")]
    [InlineData("NotificationDeliveries", "AspNetUsers")]
    [InlineData("ContactConsentEntries", "Customers")]
    [InlineData("IbsCbsRules", "TaxProfileTemplates")]
    public void Dependents_are_deleted_before_their_principals(string dependent, string principal)
    {
        var dependentIndex = IndexOf(dependent);
        var principalIndex = IndexOf(principal);

        Assert.True(dependentIndex >= 0, $"{dependent} missing from the plan.");
        Assert.True(principalIndex >= 0, $"{principal} missing from the plan.");
        Assert.True(dependentIndex < principalIndex, $"{dependent} must be purged before {principal}.");
    }

    [Fact]
    public void Self_referencing_expense_categories_are_unlinked_first()
    {
        var categories = Plan.Single(t => t.Table == "ExpenseCategories");
        Assert.Contains("ParentId", categories.SelfReferenceColumns);
    }
}
