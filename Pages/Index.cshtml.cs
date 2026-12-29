using BankingManagementSystem.Data;
using BankingManagementSystem.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BankingManagementSystem.Pages;

public class IndexModel(BankingDbContext db) : PageModel
{
    public DashboardData Data { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var accounts = await db.BankAccounts.AsNoTracking().ToListAsync();
        var loans = await db.Loans.AsNoTracking().Where(x => x.Status == "Disbursed").ToListAsync();
        var transactions = await db.BankingTransactions.AsNoTracking()
            .Include(x => x.Member).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync();
        var lastWeek = DateTime.UtcNow.Date.AddDays(-6);
        var weekTransactions = await db.BankingTransactions.AsNoTracking().Where(x => x.CreatedAt >= lastWeek).ToListAsync();
        var pendingLoans = await db.Loans.CountAsync(x => x.Status == "Pending");

        Data = new DashboardData
        {
            Members = await db.Members.CountAsync(),
            ActiveAccounts = accounts.Count(x => x.Status == "Active"),
            TotalDeposits = accounts.Where(x => x.Status == "Active").Sum(x => x.Balance),
            OutstandingLoans = loans.Sum(x => x.Principal - x.AmountRepaid),
            PendingApprovals = pendingLoans,
            TotalTransactions = await db.BankingTransactions.CountAsync(),
            RecentTransactions = transactions.Select(x => new DashboardTransaction
            {
                Reference = x.Reference,
                Member = x.Member?.FullName ?? "Bank operation",
                Description = x.Description,
                Time = x.CreatedAt.ToLocalTime().ToString("dd MMM, hh:mm tt"),
                Amount = x.Amount,
                Type = x.ToAccountId.HasValue ? "Credit" : "Debit"
            }).ToList(),
            WeeklyValues = Enumerable.Range(0, 7).Select(offset =>
            {
                var day = DateTime.UtcNow.Date.AddDays(offset - 6);
                var daily = weekTransactions.Where(x => x.CreatedAt.Date == day).Sum(x => x.Amount);
                return new DailyActivity { Day = day.ToLocalTime().ToString("ddd"), Amount = daily };
            }).ToList()
        };
    }
}

public class DashboardData
{
    public int Members { get; set; }
    public int ActiveAccounts { get; set; }
    public decimal TotalDeposits { get; set; }
    public decimal OutstandingLoans { get; set; }
    public int PendingApprovals { get; set; }
    public int TotalTransactions { get; set; }
    public List<DashboardTransaction> RecentTransactions { get; set; } = new();
    public List<DailyActivity> WeeklyValues { get; set; } = new();
}
public class DashboardTransaction
{
    public string Reference { get; set; } = "";
    public string Member { get; set; } = "";
    public string Description { get; set; } = "";
    public string Time { get; set; } = "";
    public decimal Amount { get; set; }
    public string Type { get; set; } = "Debit";
}
public class DailyActivity { public string Day { get; set; } = ""; public decimal Amount { get; set; } }
