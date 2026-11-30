using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using RoyalStore.Domain.Accounts;
using RoyalStore.Domain.Tenants;

namespace RoyalStore.Infrastructure.Accounts;

/// <summary>One table to empty for a tenant: where it lives, its TenantId column, and the nullable
/// self-references to clear first (a self-referencing Restrict FK would otherwise block the DELETE).</summary>
internal sealed record PurgeTable(string? Schema, string Table, string TenantColumn, IReadOnlyList<string> SelfReferenceColumns)
{
    public string QualifiedName => Schema is null ? Quote(Table) : $"{Quote(Schema)}.{Quote(Table)}";

    public static string Quote(string identifier) => $"\"{identifier.Replace("\"", "\"\"")}\"";
}

/// <summary>
/// Derives, from the EF model, every table holding tenant rows and an order to empty them in:
/// dependents before principals, so no foreign key (Restrict included) is ever violated. Reading the
/// model instead of a hand-kept list means a table added later is purged without anyone remembering.
/// </summary>
internal static class TenantPurgePlan
{
    private const string TenantIdProperty = "TenantId";

    /// <summary>Never purged: the erasure audit record itself.</summary>
    private static readonly HashSet<Type> Excluded = [typeof(AccountDeletionRequest), typeof(Tenant)];

    public static IReadOnlyList<PurgeTable> Build(IModel model)
    {
        var entityTypes = model.GetEntityTypes()
            .Where(t => !t.IsOwned() && t.FindPrimaryKey() is not null && t.GetTableName() is not null)
            .Where(t => !Excluded.Contains(t.ClrType))
            .Where(t => t.FindProperty(TenantIdProperty) is not null)
            .ToList();

        var tables = entityTypes
            .GroupBy(t => (Schema: t.GetSchema(), Table: t.GetTableName()!))
            .ToDictionary(g => g.Key, g => g.ToList());

        // Edges: dependent table → principal tables it points at (inside the purge set).
        var principalsOf = tables.Keys.ToDictionary(k => k, _ => new HashSet<(string?, string)>());
        var selfReferences = tables.Keys.ToDictionary(k => k, _ => new List<string>());

        foreach (var (table, types) in tables)
        {
            var store = StoreObjectIdentifier.Table(table.Table, table.Schema);
            foreach (var foreignKey in types.SelectMany(t => t.GetForeignKeys()))
            {
                var principal = (foreignKey.PrincipalEntityType.GetSchema(), foreignKey.PrincipalEntityType.GetTableName()!);
                if (!tables.ContainsKey(principal))
                    continue;

                if (principal == table)
                {
                    if (foreignKey.Properties.All(p => p.IsNullable))
                        selfReferences[table].AddRange(foreignKey.Properties.Select(p => p.GetColumnName(store)!));
                    continue;
                }

                principalsOf[table].Add(principal);
            }
        }

        // Kahn's algorithm on "is referenced by": a table can go once nothing left points at it.
        var remaining = new HashSet<(string?, string)>(tables.Keys);
        var ordered = new List<(string? Schema, string Table)>();

        while (remaining.Count > 0)
        {
            var ready = remaining
                .Where(candidate => !remaining.Any(other => other != candidate && principalsOf[other].Contains(candidate)))
                .OrderBy(t => t.Item2, StringComparer.Ordinal)
                .ToList();

            // A cycle between tables: emit the rest as-is; the transaction rolls back if Postgres
            // refuses, and the worker logs it (no such cycle exists in the model today).
            if (ready.Count == 0)
                ready = remaining.OrderBy(t => t.Item2, StringComparer.Ordinal).ToList();

            foreach (var table in ready)
            {
                ordered.Add(table);
                remaining.Remove(table);
            }
        }

        return ordered.Select(table =>
        {
            var store = StoreObjectIdentifier.Table(table.Table, table.Schema);
            var tenantColumn = tables[table][0].FindProperty(TenantIdProperty)!.GetColumnName(store)!;
            return new PurgeTable(table.Schema, table.Table, tenantColumn, selfReferences[table].Distinct().ToList());
        }).ToList();
    }
}
