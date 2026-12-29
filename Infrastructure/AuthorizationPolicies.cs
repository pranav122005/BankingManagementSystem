using Microsoft.AspNetCore.Authorization;

namespace BankingManagementSystem.Infrastructure;

/// <summary>
/// Centralized role names and authorization policy definitions.
/// </summary>
public static class AuthorizationPolicies
{
    public const string RoleAdmin = "Admin";
    public const string RoleManager = "Manager";
    public const string RoleTeller = "Teller";
    public const string RoleAuditor = "Auditor";

    public const string AdminOnly = "AdminOnly";
    public const string ManagerOrAdmin = "ManagerOrAdmin";
    public const string StaffWrite = "StaffWrite";
    public const string ReportExport = "ReportExport";
    public const string HrPayrollAccess = "HrPayrollAccess";

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(AdminOnly, policy => policy.RequireRole(RoleAdmin));
        options.AddPolicy(ManagerOrAdmin, policy => policy.RequireRole(RoleAdmin, RoleManager));
        options.AddPolicy(StaffWrite, policy => policy.RequireRole(RoleAdmin, RoleManager, RoleTeller));
        options.AddPolicy(ReportExport, policy => policy.RequireRole(RoleAdmin, RoleManager, RoleAuditor));
        options.AddPolicy(HrPayrollAccess, policy => policy.RequireRole(RoleAdmin, RoleManager));
    }
}
