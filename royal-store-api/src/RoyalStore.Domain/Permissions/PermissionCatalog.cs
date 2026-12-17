namespace RoyalStore.Domain.Permissions;

/// <summary>
/// The fixed, system-wide catalogue of permissions. Identical for every tenant;
/// never varies at runtime.
/// </summary>
public static class PermissionCatalog
{
    public static IReadOnlyList<PermissionEntry> All { get; } =
    [
        new(Permission.SalesCreate, "sales.create", PermissionResource.Sales, "Create sale"),
        new(Permission.SalesCancel, "sales.cancel", PermissionResource.Sales, "Cancel sale"),
        new(Permission.SalesRefund, "sales.refund", PermissionResource.Sales, "Refund sale"),
        new(Permission.SalesApplyDiscount, "sales.applyDiscount", PermissionResource.Sales, "Apply discount"),
        new(Permission.SalesOverridePrice, "sales.overridePrice", PermissionResource.Sales, "Override price"),

        new(Permission.CashRegisterOpen, "cashRegister.open", PermissionResource.CashRegister, "Open register"),
        new(Permission.CashRegisterClose, "cashRegister.close", PermissionResource.CashRegister, "Close register"),
        new(Permission.CashRegisterCashDrop, "cashRegister.cashDrop", PermissionResource.CashRegister, "Cash drop"),
        new(Permission.CashRegisterView, "cashRegister.view", PermissionResource.CashRegister, "View registers and their movements"),

        new(Permission.InventoryView, "inventory.view", PermissionResource.Inventory, "View inventory"),
        new(Permission.InventoryAdjust, "inventory.adjust", PermissionResource.Inventory, "Adjust inventory"),
        new(Permission.InventoryReceive, "inventory.receive", PermissionResource.Inventory, "Receive stock"),
        new(Permission.InventoryViewCost, "inventory.viewCost", PermissionResource.Inventory, "View cost"),

        new(Permission.CustomersManageCredit, "customers.manageCredit", PermissionResource.Customers, "Manage customer credit"),
        new(Permission.CustomersCreate, "customers.create", PermissionResource.Customers, "Create customer"),
        new(Permission.CustomersView, "customers.view", PermissionResource.Customers, "View customers, their cashback and purchases"),
        new(Permission.CustomersEdit, "customers.edit", PermissionResource.Customers, "Edit, deactivate and reactivate customers and their addresses"),

        new(Permission.ReportsViewFinancials, "reports.viewFinancials", PermissionResource.Reports, "View financial reports"),

        new(Permission.UsersManage, "users.manage", PermissionResource.Users, "Manage users"),

        new(Permission.RolesManage, "roles.manage", PermissionResource.Roles, "Manage roles"),

        new(Permission.SystemManagerOverride, "system.managerOverride", PermissionResource.System, "Manager override"),

        new(Permission.CatalogManageTaxProfiles, "catalog.manageTaxProfiles", PermissionResource.Catalog, "Manage tax profile templates"),
        new(Permission.CatalogManagePriceLists, "catalog.managePriceLists", PermissionResource.Catalog, "Manage price lists"),

        new(Permission.ExpensesView, "expenses.view", PermissionResource.Expenses, "View operating expenses"),
        new(Permission.ExpensesCreate, "expenses.create", PermissionResource.Expenses, "Record and edit operating expenses"),
        new(Permission.ExpensesCancel, "expenses.cancel", PermissionResource.Expenses, "Cancel operating expenses"),
        new(Permission.ExpensesRegisterPayment, "expenses.registerPayment", PermissionResource.Expenses, "Register expense payment"),
        new(Permission.ExpensesReversePayment, "expenses.reversePayment", PermissionResource.Expenses, "Reverse expense payment"),
        new(Permission.ExpensesManageCategories, "expenses.manageCategories", PermissionResource.Expenses, "Manage expense categories, cost centers and financial accounts"),
        new(Permission.ExpensesManageRecurrences, "expenses.manageRecurrences", PermissionResource.Expenses, "Manage recurring expense templates"),
        new(Permission.ExpensesViewReports, "expenses.viewReports", PermissionResource.Expenses, "View expense reports"),

        new(Permission.ReceivablesView, "receivables.view", PermissionResource.Receivables, "View accounts receivable"),
        new(Permission.ReceivablesReceive, "receivables.receive", PermissionResource.Receivables, "Receive installments and reverse receipts"),
    ];

    private static readonly Dictionary<Permission, PermissionEntry> ByPermission =
        All.ToDictionary(e => e.Permission);

    private static readonly Dictionary<string, Permission> ByName =
        All.ToDictionary(e => e.Name, e => e.Permission, StringComparer.OrdinalIgnoreCase);

    public static bool TryParse(string? name, out Permission permission)
    {
        if (!string.IsNullOrWhiteSpace(name) &&
            ByName.TryGetValue(name.Trim(), out permission))
        {
            return true;
        }

        permission = default;
        return false;
    }

    public static string NameOf(Permission permission) => ByPermission[permission].Name;

    public static PermissionResource ResourceOf(Permission permission) => ByPermission[permission].Resource;

    public static string LabelOf(Permission permission) => ByPermission[permission].Label;
}
