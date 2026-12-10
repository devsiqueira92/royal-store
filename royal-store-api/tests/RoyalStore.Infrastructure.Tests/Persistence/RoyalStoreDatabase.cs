using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Customers;
using RoyalStore.Domain.Identity;
using RoyalStore.Domain.Loyalty;
using RoyalStore.Infrastructure.Persistence;
using RoyalStore.Infrastructure.Persistence.Encryption;
using RoyalStore.Infrastructure.Persistence.Interceptors;
using RoyalStore.Infrastructure.Security.Encryption;
using RoyalStore.Infrastructure.Tests.Security;

namespace RoyalStore.Infrastructure.Tests.Persistence;

/// <summary>
/// The production <see cref="RoyalStoreContext"/> on an in-memory SQLite: real mappings, encryption, unique indexes,
/// tenant filters and audit stamps. Shared by a test class, so each test works in a store of its own.
/// <para>What it cannot run is SQL that only Npgsql translates, such as ordering by a DateTimeOffset.</para>
/// </summary>
public sealed class RoyalStoreDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly AesGcmEncryptionService _encryption = TestKeys.Service();
    private readonly AuditInterceptor _audit = new(new ServiceCollection()
        .AddScoped<ICurrentUserService, NoUser>()
        .BuildServiceProvider()
        .GetRequiredService<IServiceScopeFactory>());

    public RoyalStoreDatabase()
    {
        _connection.Open();
        // PostgreSQL function behind the generated search columns.
        _connection.CreateFunction("fn_normalize_search_text", (string? text) => text?.ToLowerInvariant(), isDeterministic: true);

        using var context = Context(Guid.NewGuid());
        context.Database.EnsureCreated();
        foreach (var role in (string[])[Role.Admin, Role.Manager, Role.Seller])
            context.Roles.Add(new IdentityRole(role) { Id = role, NormalizedName = role.ToUpperInvariant() });
        context.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    /// <summary>A new context, as one request or worker run of <paramref name="tenantId"/> would have.</summary>
    public RoyalStoreContext Context(Guid tenantId) => Context(new Store(tenantId));

    /// <summary>A new context whose tenant comes from <paramref name="tenant"/>, e.g. the ambient one of a worker.</summary>
    public RoyalStoreContext Context(ITenantContext tenant) => new(
        new DbContextOptionsBuilder<RoyalStoreContext>()
            .UseSqlite(_connection)
            .AddInterceptors(_audit, new BlindIndexInterceptor(_encryption))
            .Options,
        tenant,
        _encryption);

    public async Task<string> AddUserAsync(Guid tenantId, string role, bool erased = false)
    {
        var user = UserEntity.Create($"{Guid.NewGuid():N}@store.test", tenantId).Value;
        user.PasswordHash = "hash";
        if (erased)
            user.Anonymize();

        await using var context = Context(tenantId);
        context.Users.Add(user);
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = role });
        await context.SaveChangesAsync();
        return user.Id;
    }

    /// <param name="acceptsContact">Unlike in production, they accept to be phoned unless a test says otherwise.</param>
    public async Task<Customer> AddCustomerAsync(Guid tenantId, string name, DateOnly? birthDate,
        string? phone = "11987650001", bool active = true, bool acceptsContact = true)
    {
        await using var context = Context(tenantId);
        var tier = await context.LoyaltyTiers.FirstOrDefaultAsync();
        if (tier is null)
            context.LoyaltyTiers.Add(tier = LoyaltyTier.Create(tenantId, "Standard", 0m, 30).Value);

        var customer = Customer.Create(tenantId, name, null, phone, tier.Id, birthDate).Value;
        if (acceptsContact)
            customer.AcceptContact(ContactTerms.Current.Version, DateTimeOffset.UtcNow);
        if (!active)
            customer.Deactivate();

        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        return customer;
    }

    /// <summary>The SQLite counterpart of NpgsqlUniqueConstraintDetector. SQLite names the columns, not the index.</summary>
    public sealed class UniqueDetector(string columnsOfNamedIndex) : IUniqueConstraintDetector
    {
        private const int UniqueViolation = 2067;

        public bool IsUniqueViolation(Exception exception) => Find(exception) is not null;

        public bool IsUniqueViolation(Exception exception, string constraintName) =>
            Find(exception)?.Message.Contains(columnsOfNamedIndex) == true;

        private static SqliteException? Find(Exception? exception) => exception switch
        {
            null => null,
            SqliteException { SqliteExtendedErrorCode: UniqueViolation } violation => violation,
            _ => Find(exception.InnerException),
        };
    }

    private sealed record Store(Guid TenantId) : ITenantContext;

    private sealed class NoUser : ICurrentUserService
    {
        public string? CurrentUserId => null;
    }
}
