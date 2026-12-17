namespace RoyalStore.Domain.Permissions;

public enum Permission
{
    SalesCreate,
    SalesCancel,
    SalesRefund,
    SalesApplyDiscount,
    SalesOverridePrice,

    CashRegisterOpen,
    CashRegisterClose,
    CashRegisterCashDrop,
    CashRegisterView,

    InventoryView,
    InventoryAdjust,
    InventoryReceive,
    InventoryViewCost,

    CustomersManageCredit,
    CustomersCreate,

    ReportsViewFinancials,

    UsersManage,

    RolesManage,

    SystemManagerOverride,

    CatalogManageTaxProfiles,
    CatalogManagePriceLists,

    ExpensesView,
    ExpensesCreate,
    ExpensesCancel,
    ExpensesRegisterPayment,
    ExpensesReversePayment,
    ExpensesManageCategories,
    ExpensesManageRecurrences,
    ExpensesViewReports,

    // Appended, not grouped with the other Customers values, so no existing member changes its number.
    CustomersView,
    CustomersEdit,

    ReceivablesView,
    ReceivablesReceive,
}
