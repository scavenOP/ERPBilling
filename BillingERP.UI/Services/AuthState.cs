using BillingERP.Core.Entities;
using BillingERP.Core.Enums;

namespace BillingERP.UI.Services;

public class AuthState
{
    public User? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser != null;

    public event Action? OnChange;

    public void Login(User user)
    {
        CurrentUser = user;
        OnChange?.Invoke();
    }

    public void Logout()
    {
        CurrentUser = null;
        OnChange?.Invoke();
    }

    public bool HasAccess(string section)
    {
        if (CurrentUser == null) return false;
        var role = CurrentUser.Role;

        return section switch
        {
            "dashboard" => true,
            "pos" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager or UserRole.Cashier,
            "sales" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager or UserRole.Cashier,
            "invoices" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager or UserRole.Accountant,
            "customers" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager or UserRole.Cashier,
            "products" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager or UserRole.StockKeeper,
            "categories" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager,
            "stock" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager or UserRole.StockKeeper,
            "suppliers" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager or UserRole.StockKeeper,
            "purchase" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager or UserRole.StockKeeper,
            "payments" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Accountant,
            "expenses" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Accountant,
            "reports" => role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Manager or UserRole.Accountant,
            "settings" => role is UserRole.SuperAdmin or UserRole.Admin,
            "users" => role is UserRole.SuperAdmin or UserRole.Admin,
            _ => role is UserRole.SuperAdmin
        };
    }
}
