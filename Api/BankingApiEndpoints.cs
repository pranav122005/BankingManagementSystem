using BankingManagementSystem.Data;
using BankingManagementSystem.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BankingManagementSystem.Api;

/// <summary>
/// Authenticated REST Minimal API endpoints for cooperative banking read operations and integrations.
/// </summary>
public static class BankingApiEndpoints
{
    public static IEndpointRouteBuilder MapBankingApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1")
            .RequireAuthorization()
            .RequireRateLimiting("api");

        api.MapGet("/dashboard", async (BankingDbContext db, CancellationToken ct) =>
        {
            var members = await db.Members.CountAsync(ct);
            var activeAccounts = await db.BankAccounts.CountAsync(x => x.Status == "Active", ct);
            var totalDeposits = (await db.BankAccounts.AsNoTracking()
                .Where(x => x.Status == "Active")
                .Select(x => x.Balance)
                .ToListAsync(ct)).Sum();
            var outstandingLoans = (await db.Loans.AsNoTracking()
                .Where(x => x.Status == "Disbursed")
                .Select(x => new { x.Principal, x.AmountRepaid })
                .ToListAsync(ct)).Sum(x => Math.Max(0m, x.Principal - x.AmountRepaid));
            var pendingLoans = await db.Loans.CountAsync(x => x.Status == "Pending", ct);
            var totalTransactions = await db.BankingTransactions.CountAsync(ct);

            return Results.Ok(new
            {
                members,
                activeAccounts,
                totalDeposits,
                outstandingLoans,
                pendingLoans,
                totalTransactions,
                generatedAtUtc = DateTime.UtcNow
            });
        });

        api.MapGet("/members", async (
            BankingDbContext db,
            string? search,
            int page = 1,
            int pageSize = 25,
            CancellationToken ct = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = db.Members.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(x => x.FullName.ToLower().Contains(term) || x.MemberNumber.ToLower().Contains(term));
            }

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(x => x.JoinedAt)
                .ThenByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.Id,
                    x.MemberNumber,
                    x.FullName,
                    x.Phone,
                    x.Email,
                    x.Status,
                    x.JoinedAt
                })
                .ToListAsync(ct);

            return Results.Ok(new { page, pageSize, total, totalPages = (int)Math.Ceiling(total / (double)pageSize), items });
        });

        api.MapGet("/accounts", async (
            BankingDbContext db,
            int? memberId,
            string? status,
            int page = 1,
            int pageSize = 25,
            CancellationToken ct = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = db.BankAccounts.AsNoTracking();
            if (memberId.HasValue) query = query.Where(x => x.MemberId == memberId.Value);
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status.Trim());

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(x => x.OpenedAt)
                .ThenByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.Id,
                    x.AccountNumber,
                    x.MemberId,
                    x.AccountType,
                    x.Balance,
                    x.Status,
                    x.OpenedAt
                })
                .ToListAsync(ct);

            return Results.Ok(new { page, pageSize, total, totalPages = (int)Math.Ceiling(total / (double)pageSize), items });
        });

        api.MapGet("/transactions", async (
            BankingDbContext db,
            int? accountId,
            int page = 1,
            int pageSize = 25,
            CancellationToken ct = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = db.BankingTransactions.AsNoTracking();
            if (accountId.HasValue)
                query = query.Where(x => x.FromAccountId == accountId.Value || x.ToAccountId == accountId.Value);

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.Id,
                    x.Reference,
                    x.Type,
                    x.FromAccountId,
                    x.ToAccountId,
                    x.MemberId,
                    x.Amount,
                    x.Description,
                    x.Status,
                    x.IsReversed,
                    x.PostedBy,
                    x.CreatedAt
                })
                .ToListAsync(ct);

            return Results.Ok(new { page, pageSize, total, totalPages = (int)Math.Ceiling(total / (double)pageSize), items });
        });

        api.MapGet("/transactions/{id:long}/receipt", async (long id, BankingDbContext db, CancellationToken ct) =>
        {
            var tx = await db.BankingTransactions.AsNoTracking()
                .Include(x => x.Member)
                .Include(x => x.FromAccount)
                .Include(x => x.ToAccount)
                .FirstOrDefaultAsync(x => x.Id == id, ct);

            if (tx is null) return Results.NotFound();

            return Results.Ok(new
            {
                tx.Id,
                tx.Reference,
                tx.Type,
                tx.Status,
                tx.Amount,
                tx.Description,
                memberName = tx.Member?.FullName,
                memberNumber = tx.Member?.MemberNumber,
                fromAccount = tx.FromAccount?.AccountNumber,
                toAccount = tx.ToAccount?.AccountNumber,
                tx.PostedBy,
                tx.IsReversed,
                tx.CreatedAt
            });
        });

        api.MapGet("/loans/{id:int}/schedule", async (int id, BankingDbContext db, CancellationToken ct) =>
        {
            var loanExists = await db.Loans.AsNoTracking().AnyAsync(x => x.Id == id, ct);
            if (!loanExists) return Results.NotFound();

            var installments = await db.LoanInstallments.AsNoTracking()
                .Where(x => x.LoanId == id)
                .OrderBy(x => x.InstallmentNumber)
                .Select(x => new
                {
                    x.Id,
                    x.InstallmentNumber,
                    x.DueDate,
                    x.EmiAmount,
                    x.PrincipalDue,
                    x.InterestDue,
                    x.Status,
                    x.PaidAt
                })
                .ToListAsync(ct);

            return Results.Ok(new { loanId = id, installments });
        });

        api.MapGet("/branches", async (BankingDbContext db, CancellationToken ct) =>
        {
            var branches = await db.Branches.AsNoTracking()
                .OrderBy(x => x.Code)
                .Select(x => new
                {
                    x.Id,
                    x.Code,
                    x.Name,
                    x.Address,
                    x.Phone,
                    x.IfscCode,
                    x.IsHeadOffice,
                    x.Status
                })
                .ToListAsync(ct);

            return Results.Ok(branches);
        });

        api.MapGet("/accounting/trial-balance", async (BankingDbContext db, CancellationToken ct) =>
        {
            var accounts = await db.ChartOfAccounts.AsNoTracking().OrderBy(x => x.Code).ToListAsync(ct);
            var lines = await db.JournalLines.AsNoTracking()
                .Select(x => new { x.ChartOfAccountId, x.Debit, x.Credit })
                .ToListAsync(ct);

            var grouped = lines.GroupBy(x => x.ChartOfAccountId)
                .ToDictionary(g => g.Key, g => new { Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) });

            var rows = accounts.Select(a =>
            {
                var totals = grouped.TryGetValue(a.Id, out var t) ? t : new { Debit = 0m, Credit = 0m };
                return new
                {
                    a.Code,
                    a.Name,
                    a.AccountType,
                    debit = totals.Debit,
                    credit = totals.Credit,
                    netBalance = totals.Debit - totals.Credit
                };
            }).ToList();

            return Results.Ok(new
            {
                totalDebit = rows.Sum(x => x.debit),
                totalCredit = rows.Sum(x => x.credit),
                isBalanced = rows.Sum(x => x.debit) == rows.Sum(x => x.credit),
                accounts = rows
            });
        }).RequireAuthorization(AuthorizationPolicies.ReportExport);

        return app;
    }
}
