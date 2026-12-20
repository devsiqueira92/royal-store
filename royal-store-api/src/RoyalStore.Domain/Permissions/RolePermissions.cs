using RoyalStore.Domain.Const;

namespace RoyalStore.Domain.Permissions;

/// <summary>
/// The baseline permission set every holder of a role receives automatically,
/// with no individual grant required.
/// </summary>
public static class RolePermissions
{
    private static readonly IReadOnlySet<Permission> AllPermissions =
        PermissionCatalog.All.Select(e => e.Permission).ToHashSet();

    private static readonly IReadOnlySet<Permission> SellerBaseline = new HashSet<Permission>
    {
        Permission.SalesCreate,
        Permission.SalesCancel,
        Permission.SalesRefund,
        Permission.SalesApplyDiscount,
        Permission.SalesOverridePrice,
        // Picking and reading the customer at checkout.
        Permission.CustomersView,
    };

    /// <summary>Customer management, which managers had through the AdminOrManager policy before the customer
    /// routes moved to permissions.</summary>
    private static readonly IReadOnlySet<Permission> ManagerBaseline = new HashSet<Permission>
    {
        Permission.CustomersView,
        Permission.CustomersCreate,
        Permission.CustomersEdit,
        // Managers keep the catalog (AdminOrManager): purchases and stock corrections go with it (074).
        Permission.InventoryView,
        Permission.InventoryReceive,
        Permission.InventoryAdjust,
    };

    private static readonly IReadOnlySet<Permission> Empty = new HashSet<Permission>();

    public static IReadOnlySet<Permission> ForRole(string? role) => role switch
    {
        Role.Admin => AllPermissions,
        Role.Seller => SellerBaseline,
        Role.Manager => ManagerBaseline,
        _ => Empty,
    };
}
