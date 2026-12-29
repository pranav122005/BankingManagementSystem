using BankingManagementSystem.Data;
using BankingManagementSystem.Models;
using BankingManagementSystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace BankingManagementSystem.Pages;

public class ModulesModel(
    BankingDbContext db,
    BankingService banking,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Module { get; set; } = "Members";
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }

    public List<Member> Members { get; private set; } = new();
    public List<BankAccount> Accounts { get; private set; } = new();
    public List<BankingTransaction> Transactions { get; private set; } = new();
    public List<ShareTransaction> ShareTransactions { get; private set; } = new();
    public List<Loan> Loans { get; private set; } = new();
    public List<StandingInstruction> Instructions { get; private set; } = new();
    public List<LedgerEntry> LedgerEntries { get; private set; } = new();
    public List<AuditLog> AuditLogs { get; private set; } = new();
    public List<ApplicationUser> Users { get; private set; } = new();
    public List<SelectListItem> MemberOptions { get; private set; } = new();
    public List<SelectListItem> AccountOptions { get; private set; } = new();
    public List<string> Roles { get; private set; } = new();
    public Dictionary<string, string> UserRolesMap { get; private set; } = new();
    public decimal TotalLedgerDebits { get; private set; }
    public decimal TotalLedgerCredits { get; private set; }
    public decimal ShareUnitsOutstanding { get; private set; }
    public decimal ShareCapital { get; private set; }
    public string Actor => User.Identity?.Name ?? "system";

    [BindProperty] public string MemberFullName { get; set; } = "";
    [BindProperty] public string? MemberPhone { get; set; }
    [BindProperty] public string? MemberEmail { get; set; }
    [BindProperty] public string? MemberAddress { get; set; }
    [BindProperty] public string? MemberIdentityNumber { get; set; }
    [BindProperty] public int MemberId { get; set; }
    [BindProperty] public string MemberStatus { get; set; } = "Active";

    [BindProperty] public int AccountMemberId { get; set; }
    [BindProperty] public string AccountType { get; set; } = "Savings";
    [BindProperty] public int AccountId { get; set; }
    [BindProperty] public string AccountStatus { get; set; } = "Active";

    [BindProperty] public string TransactionType { get; set; } = "Deposit";
    [BindProperty] public int SourceAccountId { get; set; }
    [BindProperty] public int DestinationAccountId { get; set; }
    [BindProperty] public decimal Amount { get; set; }
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public string ReversalReason { get; set; } = "";

    [BindProperty] public int ShareMemberId { get; set; }
    [BindProperty] public string ShareType { get; set; } = "Purchase";
    [BindProperty] public decimal ShareUnits { get; set; }
    [BindProperty] public decimal ShareUnitPrice { get; set; } = 10m;

    [BindProperty] public int LoanMemberId { get; set; }
    [BindProperty] public int LoanAccountId { get; set; }
    [BindProperty] public decimal LoanPrincipal { get; set; }
    [BindProperty] public double LoanInterestRate { get; set; } = 10;
    [BindProperty] public int LoanTermMonths { get; set; } = 12;
    [BindProperty] public string LoanPurpose { get; set; } = "";
    [BindProperty] public int LoanId { get; set; }
    [BindProperty] public int RepaymentAccountId { get; set; }
    [BindProperty] public decimal RepaymentAmount { get; set; }

    [BindProperty] public int StandingSourceAccountId { get; set; }
    [BindProperty] public int StandingDestinationAccountId { get; set; }
    [BindProperty] public decimal StandingAmount { get; set; }
    [BindProperty] public string StandingFrequency { get; set; } = "Monthly";
    [BindProperty] public DateTime StandingFirstRun { get; set; } = DateTime.Today.AddDays(1);
    [BindProperty] public int StandingInstructionId { get; set; }
    [BindProperty] public bool StandingActive { get; set; }

    [BindProperty] public string NewUserFullName { get; set; } = "";
    [BindProperty] public string NewUserEmail { get; set; } = "";
    [BindProperty] public string NewUserPassword { get; set; } = "";
    [BindProperty] public string NewUserRole { get; set; } = "Teller";

    public async Task<IActionResult> OnGetAsync()
    {
        Module = NormalizeModule(Module);
        await LoadDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateMemberAsync()
    {
        if (!HasRole("Teller", "Manager", "Admin")) return Forbid();
        try { await banking.CreateMemberAsync(MemberFullName, MemberPhone, MemberEmail, MemberAddress, MemberIdentityNumber, Actor); TempData["Success"] = "Member registered successfully."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Members" });
    }

    public async Task<IActionResult> OnPostUpdateMemberAsync()
    {
        if (!HasRole("Manager", "Admin")) return Forbid();
        try { await banking.UpdateMemberAsync(MemberId, MemberFullName, MemberPhone, MemberEmail, MemberAddress, MemberStatus, Actor); TempData["Success"] = "Member details updated."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Members" });
    }

    public async Task<IActionResult> OnPostCreateAccountAsync()
    {
        if (!HasRole("Teller", "Manager", "Admin")) return Forbid();
        try { await banking.CreateAccountAsync(AccountMemberId, AccountType, Actor); TempData["Success"] = "Account opened successfully with a zero opening balance."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Accounts" });
    }

    public async Task<IActionResult> OnPostSetAccountStatusAsync()
    {
        if (!HasRole("Manager", "Admin")) return Forbid();
        try { await banking.SetAccountStatusAsync(AccountId, AccountStatus, Actor); TempData["Success"] = "Account status updated."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Accounts" });
    }

    public async Task<IActionResult> OnPostPostTransactionAsync()
    {
        if (!HasRole("Teller", "Manager", "Admin")) return Forbid();
        try
        {
            switch (TransactionType)
            {
                case "Deposit": await banking.DepositAsync(SourceAccountId, Amount, Description, Actor); break;
                case "Withdrawal": await banking.WithdrawAsync(SourceAccountId, Amount, Description, Actor); break;
                case "Transfer": await banking.TransferAsync(SourceAccountId, DestinationAccountId, Amount, Description, Actor); break;
                default: throw new InvalidOperationException("Choose deposit, withdrawal or transfer.");
            }
            TempData["Success"] = $"{TransactionType} posted successfully.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = Module == "Deposits" ? "Deposits" : "Transactions" });
    }

    public async Task<IActionResult> OnPostReverseTransactionAsync(long transactionId)
    {
        if (!HasRole("Manager", "Admin")) return Forbid();
        try { await banking.ReverseTransactionAsync(transactionId, ReversalReason, Actor); TempData["Success"] = "Transaction reversed. The original entry has been preserved in the audit trail."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Transactions" });
    }

    public async Task<IActionResult> OnPostRecordShareAsync()
    {
        if (!HasRole("Teller", "Manager", "Admin")) return Forbid();
        try { await banking.RecordShareAsync(ShareMemberId, ShareType, ShareUnits, ShareUnitPrice, Actor); TempData["Success"] = $"Share {ShareType.ToLowerInvariant()} recorded."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Share Management" });
    }

    public async Task<IActionResult> OnPostApplyLoanAsync()
    {
        if (!HasRole("Teller", "Manager", "Admin")) return Forbid();
        try { await banking.ApplyForLoanAsync(LoanMemberId, LoanAccountId, LoanPrincipal, LoanInterestRate, LoanTermMonths, LoanPurpose, Actor); TempData["Success"] = "Loan application submitted for review."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Loans" });
    }

    public async Task<IActionResult> OnPostDecideLoanAsync(int loanId, bool approve)
    {
        if (!HasRole("Manager", "Admin")) return Forbid();
        try { await banking.DecideLoanAsync(loanId, approve, Actor); TempData["Success"] = approve ? "Loan approved." : "Loan rejected."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Loans" });
    }

    public async Task<IActionResult> OnPostDisburseLoanAsync(int loanId)
    {
        if (!HasRole("Manager", "Admin")) return Forbid();
        try { await banking.DisburseLoanAsync(loanId, Actor); TempData["Success"] = "Loan amount disbursed to the selected member account."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Loans" });
    }

    public async Task<IActionResult> OnPostRepayLoanAsync()
    {
        if (!HasRole("Teller", "Manager", "Admin")) return Forbid();
        try { await banking.RepayLoanAsync(LoanId, RepaymentAccountId, RepaymentAmount, Actor); TempData["Success"] = "Loan repayment posted."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Loans" });
    }

    public async Task<IActionResult> OnPostCreateStandingInstructionAsync()
    {
        if (!HasRole("Manager", "Admin")) return Forbid();
        try { await banking.CreateStandingInstructionAsync(StandingSourceAccountId, StandingDestinationAccountId, StandingAmount, StandingFrequency, StandingFirstRun, Actor); TempData["Success"] = "Standing instruction created."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Standing Instructions" });
    }

    public async Task<IActionResult> OnPostToggleStandingInstructionAsync()
    {
        if (!HasRole("Manager", "Admin")) return Forbid();
        try { await banking.SetStandingInstructionStatusAsync(StandingInstructionId, StandingActive, Actor); TempData["Success"] = "Standing instruction status updated."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Standing Instructions" });
    }

    public async Task<IActionResult> OnPostRunStandingInstructionAsync(int id)
    {
        if (!HasRole("Manager", "Admin")) return Forbid();
        try { await banking.RunStandingInstructionAsync(id, Actor); TempData["Success"] = "Standing instruction executed successfully."; }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Standing Instructions" });
    }

    public async Task<IActionResult> OnPostCreateUserAsync()
    {
        if (!User.IsInRole("Admin")) return Forbid();
        try
        {
            if (string.IsNullOrWhiteSpace(NewUserFullName) || string.IsNullOrWhiteSpace(NewUserEmail)) throw new InvalidOperationException("Name and email are required.");
            if (!await roleManager.RoleExistsAsync(NewUserRole)) throw new InvalidOperationException("Choose a valid role.");
            var user = new ApplicationUser { UserName = NewUserEmail.Trim(), Email = NewUserEmail.Trim(), FullName = NewUserFullName.Trim(), EmailConfirmed = true, IsEnabled = true };
            var created = await userManager.CreateAsync(user, NewUserPassword);
            if (!created.Succeeded) throw new InvalidOperationException(string.Join(" ", created.Errors.Select(x => x.Description)));
            var roleResult = await userManager.AddToRoleAsync(user, NewUserRole);
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                throw new InvalidOperationException(string.Join(" ", roleResult.Errors.Select(x => x.Description)));
            }
            db.AuditLogs.Add(new AuditLog { Actor = Actor, Action = "CREATE", Entity = "User", EntityId = user.Id, Details = $"Created user {user.Email} with role {NewUserRole}" });
            await db.SaveChangesAsync();
            TempData["Success"] = "Staff login created.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { module = "Administration" });
    }

    public async Task<IActionResult> OnPostToggleUserAsync(string userId, bool enabled)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        if (!enabled && userId == userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot disable the account you are currently using.";
            return RedirectToPage(new { module = "Administration" });
        }
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) TempData["Error"] = "Staff account was not found.";
        else
        {
            user.IsEnabled = enabled;
            var result = await userManager.UpdateAsync(user);
            if (!result.Succeeded) TempData["Error"] = string.Join(" ", result.Errors.Select(x => x.Description));
            else
            {
                db.AuditLogs.Add(new AuditLog { Actor = Actor, Action = enabled ? "ENABLE" : "DISABLE", Entity = "User", EntityId = user.Id, Details = $"{(enabled ? "Enabled" : "Disabled")} staff account {user.Email}" });
                await db.SaveChangesAsync();
                TempData["Success"] = "Staff account status updated.";
            }
        }
        return RedirectToPage(new { module = "Administration" });
    }

    public async Task<IActionResult> OnGetExportTransactionsAsync()
    {
        if (!HasRole("Admin", "Manager", "Auditor")) return Forbid();
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        var rows = await db.BankingTransactions.AsNoTracking().Include(x => x.Member).OrderByDescending(x => x.CreatedAt).ToListAsync();
        var csv = new StringBuilder("Reference,Date,Type,Member,Amount,Description,Status,PostedBy\r\n");
        foreach (var x in rows)
        {
            csv.AppendLine(BankingManagementSystem.Infrastructure.CsvSanitizer.Row(
                x.Reference,
                x.CreatedAt.ToString("O"),
                x.Type,
                x.Member?.FullName ?? "",
                x.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                x.Description,
                x.Status,
                x.PostedBy));
        }
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", $"bank-transactions-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private async Task LoadDataAsync()
    {
        var memberQuery = db.Members.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim().ToLower();
            memberQuery = memberQuery.Where(x => x.FullName.ToLower().Contains(term) || x.MemberNumber.ToLower().Contains(term) || (x.Phone != null && x.Phone.Contains(term)));
        }
        Members = await memberQuery.OrderByDescending(x => x.JoinedAt).ToListAsync();
        Accounts = await db.BankAccounts.AsNoTracking().Include(x => x.Member).OrderByDescending(x => x.OpenedAt).ToListAsync();
        MemberOptions = Members.Where(x => x.Status == "Active").Select(x => new SelectListItem($"{x.MemberNumber} · {x.FullName}", x.Id.ToString())).ToList();
        AccountOptions = Accounts.Where(x => x.Status == "Active").Select(x => new SelectListItem($"{x.AccountNumber} · {x.Member?.FullName} · ₹{x.Balance:N2}", x.Id.ToString())).ToList();

        if (Module is "Transactions" or "Deposits" or "Cashbook & Ledger" or "Reports & MIS")
            Transactions = await db.BankingTransactions.AsNoTracking().Include(x => x.Member).Include(x => x.FromAccount).Include(x => x.ToAccount).OrderByDescending(x => x.CreatedAt).Take(Module == "Reports & MIS" ? 500 : 150).ToListAsync();
        if (Module == "Share Management")
        {
            ShareTransactions = await db.ShareTransactions.AsNoTracking().Include(x => x.Member).OrderByDescending(x => x.CreatedAt).ToListAsync();
            ShareUnitsOutstanding = ShareTransactions.Sum(x => x.Type is "Purchase" or "Transfer In" ? x.Units : -x.Units);
            ShareCapital = ShareTransactions.Sum(x => x.Type is "Purchase" or "Transfer In" ? x.Amount : -x.Amount);
        }
        if (Module is "Loans" or "Reports & MIS") Loans = await db.Loans.AsNoTracking().Include(x => x.Member).Include(x => x.DisbursementAccount).OrderByDescending(x => x.AppliedAt).ToListAsync();
        if (Module == "Standing Instructions") Instructions = await db.StandingInstructions.AsNoTracking().Include(x => x.FromAccount).ThenInclude(x => x!.Member).Include(x => x.ToAccount).OrderByDescending(x => x.CreatedAt).ToListAsync();
        if (Module == "Cashbook & Ledger")
        {
            LedgerEntries = await db.LedgerEntries.AsNoTracking().Include(x => x.Account).ThenInclude(x => x!.Member).Include(x => x.BankingTransaction).OrderByDescending(x => x.CreatedAt).Take(250).ToListAsync();
            TotalLedgerDebits = LedgerEntries.Sum(x => x.Debit);
            TotalLedgerCredits = LedgerEntries.Sum(x => x.Credit);
        }
        if (Module == "Administration")
        {
            AuditLogs = await db.AuditLogs.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(150).ToListAsync();
            if (User.IsInRole("Admin"))
            {
                Users = await userManager.Users.AsNoTracking().OrderBy(x => x.Email).ToListAsync();
                Roles = await roleManager.Roles.AsNoTracking().Select(x => x.Name!).ToListAsync();
                UserRolesMap.Clear();
                foreach (var u in Users)
                {
                    var assigned = await userManager.GetRolesAsync(u);
                    UserRolesMap[u.Id] = assigned.Count == 0 ? "Unassigned" : string.Join(", ", assigned);
                }
            }
        }
    }

    private bool HasRole(params string[] roles) => roles.Any(role => User.IsInRole(role));

    private static string NormalizeModule(string? module) => module?.Trim() switch
    {
        "Deposits" => "Deposits",
        "Members" => "Members",
        "Accounts" => "Accounts",
        "Share Management" => "Share Management",
        "Loans" or "Approvals" => "Loans",
        "Transactions" or "New Transaction" => "Transactions",
        "Cashbook & Ledger" => "Cashbook & Ledger",
        "Standing Instructions" => "Standing Instructions",
        "Reports & MIS" => "Reports & MIS",
        "Administration" => "Administration",
        _ => "Members"
    };

    private static string Csv(string value)
    {
        // Neutralize spreadsheet formula prefixes in user-controlled CSV text fields.
        var first = value.TrimStart();
        if (first.Length > 0 && first[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
