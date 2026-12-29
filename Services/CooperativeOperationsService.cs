using BankingManagementSystem.Data;
using BankingManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace BankingManagementSystem.Services;

public class CooperativeOperationsService(BankingDbContext db, AccountingService accounting)
{
    private static string Ref(string prefix) => $"{prefix}-{DateTime.UtcNow:yyMMddHHmmss}-{RandomNumberGenerator.GetInt32(1000,9999)}";

    public async Task SaveMemberProfileAsync(int memberId, string profession, string pinCode, string category, bool voterEligible, int? branchId)
    {
        if (!await db.Members.AnyAsync(x => x.Id == memberId)) throw new InvalidOperationException("Select a valid member.");
        if (branchId.HasValue && !await db.Branches.AnyAsync(x => x.Id == branchId.Value && x.Status == "Active")) throw new InvalidOperationException("Select an active branch.");
        var profile = await db.MemberRegistryProfiles.FirstOrDefaultAsync(x => x.MemberId == memberId);
        if (profile is null) { profile = new MemberRegistryProfile { MemberId = memberId }; db.MemberRegistryProfiles.Add(profile); }
        profile.Profession = (profession ?? string.Empty).Trim(); profile.PinCode = (pinCode ?? string.Empty).Trim(); profile.MemberCategory = category;
        profile.VoterEligible = voterEligible; profile.BranchId = branchId; profile.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public async Task SaveDepositTermsAsync(int accountId, decimal rate, int months, bool autoRenew)
    {
        if (rate < 0 || rate > 30 || months < 0 || months > 1200) throw new InvalidOperationException("Check the interest rate and tenure.");
        var account = await db.BankAccounts.FindAsync(accountId) ?? throw new InvalidOperationException("Account not found.");
        var terms = await db.DepositTerms.FirstOrDefaultAsync(x => x.AccountId == accountId);
        var isNew = terms is null;
        if (terms is null)
        {
            terms = new DepositTerms { AccountId = accountId, StartDate = DateTime.UtcNow.Date, LastInterestDate = DateTime.UtcNow.Date };
            db.DepositTerms.Add(terms);
        }
        terms.AnnualInterestRate = rate; terms.TenureMonths = months;
        if (isNew) { terms.StartDate = DateTime.UtcNow.Date; terms.LastInterestDate = DateTime.UtcNow.Date; }
        terms.MaturityDate = months > 0 ? terms.StartDate.AddMonths(months) : null;
        terms.AutoRenew = autoRenew; terms.Compounding = "Daily accrual"; terms.Status = "Active";
        await db.SaveChangesAsync();
    }

    public async Task<int> ProcessDepositMaturitiesAsync(string actor)
    {
        var due = await db.DepositTerms.Where(x => x.Status == "Active" && x.MaturityDate != null && x.MaturityDate <= DateTime.UtcNow.Date).ToListAsync();
        var count = 0;
        foreach (var terms in due)
        {
            if (terms.AutoRenew && terms.TenureMonths > 0 && terms.MaturityDate.HasValue)
            {
                terms.StartDate = terms.MaturityDate.Value.Date;
                terms.MaturityDate = terms.MaturityDate.Value.Date.AddMonths(terms.TenureMonths);
                terms.LastInterestDate = terms.StartDate;
                terms.Status = "Active";
            }
            else terms.Status = "Matured";
            db.AuditLogs.Add(new AuditLog { Actor = actor, Action = terms.AutoRenew ? "AUTO_RENEW" : "MATURE", Entity = "DepositTerms", EntityId = terms.AccountId.ToString(), Details = terms.AutoRenew ? "Deposit automatically renewed at maturity." : "Deposit reached maturity and requires renewal/closure." });
            count++;
        }
        await db.SaveChangesAsync(); return count;
    }

    public async Task RenewMaturedDepositAsync(int accountId, string actor)
    {
        var terms = await db.DepositTerms.FirstOrDefaultAsync(x => x.AccountId == accountId) ?? throw new InvalidOperationException("Deposit terms not found.");
        if (terms.Status != "Matured" || terms.TenureMonths < 1) throw new InvalidOperationException("Only a matured term deposit with a valid tenure can be renewed.");
        terms.StartDate = DateTime.UtcNow.Date; terms.MaturityDate = terms.StartDate.AddMonths(terms.TenureMonths); terms.LastInterestDate = terms.StartDate; terms.Status = "Active";
        db.AuditLogs.Add(new AuditLog { Actor = actor, Action = "RENEW", Entity = "DepositTerms", EntityId = accountId.ToString(), Details = "Matured deposit renewed." });
        await db.SaveChangesAsync();
    }

    public async Task<int> AccrueDepositInterestAsync(string actor)
    {
        var termsList = await db.DepositTerms.Where(x => x.Status == "Active" && x.AnnualInterestRate > 0).ToListAsync();
        var accountIds = termsList.Select(x => x.AccountId).Distinct().ToList();
        var accountsById = await db.BankAccounts.Where(x => accountIds.Contains(x.Id) && x.Status == "Active").ToDictionaryAsync(x => x.Id);
        var posted = 0;
        foreach (var terms in termsList)
        {
            if (!accountsById.TryGetValue(terms.AccountId, out var account)) continue;
            var today = DateTime.UtcNow.Date;
            var days = DepositInterestCalculator.CalculateAccrualDays(terms.LastInterestDate, today, terms.MaturityDate);
            if (days == 0) continue;
            var accrualThrough = terms.MaturityDate.HasValue && terms.MaturityDate.Value.Date < today ? terms.MaturityDate.Value.Date : today;
            var amount = DepositInterestCalculator.CalculateSimpleInterest(account.Balance, terms.AnnualInterestRate, days);
            if (amount <= 0) { terms.LastInterestDate = accrualThrough; await db.SaveChangesAsync(); continue; }
            await using var scope = await db.Database.BeginTransactionAsync();
            account.Balance += amount; terms.LastInterestDate = accrualThrough;
            var txn = new BankingTransaction { Reference = Ref("INT"), Type = "Deposit Interest", ToAccountId = terms.AccountId, MemberId = account.MemberId, Amount = amount, Description = $"Deposit interest for {days} days", PostedBy = actor };
            db.BankingTransactions.Add(txn); await db.SaveChangesAsync();
            db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = txn.Id, AccountId = terms.AccountId, Credit = amount, Narration = txn.Description });
            db.AccountInterestPostings.Add(new AccountInterestPosting { AccountId = terms.AccountId, PeriodKey = DateTime.UtcNow.ToString("yyyy-MM"), RatePercent = terms.AnnualInterestRate, Days = days, Amount = amount });
            var depositCode = account.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
            var branchId = await BranchForMemberAsync(account.MemberId);
            await accounting.PostAsync("Deposit Interest", txn.Id, txn.Description,
                [new("5010", amount, 0m, "Deposit interest expense", branchId), new(depositCode, 0m, amount, "Interest credited to member", branchId)], actor, branchId);
            db.AuditLogs.Add(new AuditLog { Actor = actor, Action = "INTEREST", Entity = "Account", EntityId = terms.AccountId.ToString(), Details = $"Interest credited ₹{amount:N2}" });
            await db.SaveChangesAsync(); await scope.CommitAsync(); posted++;
        }
        return posted;
    }

    public async Task GenerateLoanScheduleAsync(int loanId)
    {
        var loan = await db.Loans.FirstOrDefaultAsync(x => x.Id == loanId) ?? throw new InvalidOperationException("Loan not found.");
        if (loan.Status != "Disbursed") throw new InvalidOperationException("Disburse the loan before generating its EMI schedule.");
        if (await db.LoanInstallments.AnyAsync(x => x.LoanId == loanId)) throw new InvalidOperationException("An installment schedule already exists.");
        var outstanding = loan.OutstandingPrincipal;
        if (outstanding <= 0) throw new InvalidOperationException("Loan has no remaining principal to schedule.");
        if (loan.TermMonths < 1 || loan.TermMonths > LoanCalculator.MaxTermMonths || loan.AnnualInterestRate < 0 || loan.AnnualInterestRate > LoanCalculator.MaxAnnualInterestRate)
            throw new InvalidOperationException("Invalid loan tenure or rate.");
        var startDate = loan.DisbursedAt?.Date ?? DateTime.UtcNow.Date;
        var rows = LoanCalculator.GenerateSchedule(outstanding, (decimal)loan.AnnualInterestRate, loan.TermMonths, startDate);
        foreach (var row in rows)
        {
            db.LoanInstallments.Add(new LoanInstallment
            {
                LoanId = loanId,
                InstallmentNumber = row.InstallmentNumber,
                DueDate = row.DueDate,
                EmiAmount = row.EmiAmount,
                PrincipalDue = row.PrincipalDue,
                InterestDue = row.InterestDue,
                Status = "Due"
            });
        }
        await db.SaveChangesAsync();
    }

    public async Task PayLoanInstallmentAsync(long installmentId, int payingAccountId, string actor)
    {
        await using var scope = await db.Database.BeginTransactionAsync();
        var item = await db.LoanInstallments.FirstOrDefaultAsync(x => x.Id == installmentId) ?? throw new InvalidOperationException("Installment not found.");
        if (item.Status == "Paid") throw new InvalidOperationException("This installment is already paid.");
        if (item.DueDate.Date > DateTime.UtcNow.Date) throw new InvalidOperationException("This installment is not due yet.");
        if (await db.LoanInstallments.AnyAsync(x => x.LoanId == item.LoanId && x.InstallmentNumber < item.InstallmentNumber && x.Status != "Paid"))
            throw new InvalidOperationException("Pay earlier unpaid installments before paying this installment.");
        var loan = await db.Loans.FirstAsync(x => x.Id == item.LoanId);
        if (loan.Status != "Disbursed") throw new InvalidOperationException("The loan must be disbursed before collecting installments.");
        var account = await db.BankAccounts.FirstOrDefaultAsync(x => x.Id == payingAccountId) ?? throw new InvalidOperationException("Paying account not found.");
        if (account.MemberId != loan.MemberId || account.Status != "Active") throw new InvalidOperationException("Choose an active account belonging to the borrower.");
        var amount = item.PrincipalDue + item.InterestDue;
        if (account.Balance < amount) throw new InvalidOperationException("Insufficient account balance for the full installment.");
        if (item.PrincipalDue > loan.Principal - loan.AmountRepaid) throw new InvalidOperationException("Installment principal exceeds the loan's remaining principal.");
        account.Balance -= amount; loan.AmountRepaid += item.PrincipalDue;
        item.PrincipalPaid = item.PrincipalDue; item.InterestPaid = item.InterestDue; item.Status = "Paid"; item.PaidAt = DateTime.UtcNow;
        if (loan.AmountRepaid >= loan.Principal) { loan.Status = "Completed"; loan.ClosedAt = DateTime.UtcNow; }
        var txn = new BankingTransaction { Reference = Ref("LPM"), Type = "Loan EMI", FromAccountId = account.Id, MemberId = loan.MemberId, Amount = amount, Description = $"EMI {item.InstallmentNumber} for {loan.LoanNumber}", PostedBy = actor };
        db.BankingTransactions.Add(txn); await db.SaveChangesAsync();
        db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = txn.Id, AccountId = account.Id, Debit = amount, Narration = txn.Description });
        var dep = account.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
        var branchId = await BranchForMemberAsync(loan.MemberId);
        await accounting.PostAsync("Loan EMI", txn.Id, txn.Description,
            [new(dep, amount, 0m, "Member deposit collected for EMI", branchId), new("1100", 0m, item.PrincipalDue, "Loan principal recovered", branchId), new("4000", 0m, item.InterestDue, "Loan interest income", branchId)], actor, branchId);
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task ProcessChequePaymentAsync(int accountId, string chequeNumber, string payeeName, decimal amount, string actor)
    {
        if (!long.TryParse(chequeNumber, out var chequeValue) || string.IsNullOrWhiteSpace(payeeName) || amount <= 0)
            throw new InvalidOperationException("Enter a numeric cheque number, payee and positive amount.");
        await using var scope = await db.Database.BeginTransactionAsync();
        var account = await db.BankAccounts.FirstOrDefaultAsync(x => x.Id == accountId) ?? throw new InvalidOperationException("Account not found.");
        if (account.Status != "Active" || account.AccountType is not ("Savings" or "Current")) throw new InvalidOperationException("Cheque payment requires an active Savings or Current account.");
        chequeNumber = chequeNumber.Trim();
        var issuedBooks = await db.ChequeBooks.Where(x => x.AccountId == accountId && x.Status == "Issued").ToListAsync();
        var book = issuedBooks.OrderByDescending(x => x.IssuedAt).FirstOrDefault(x => long.TryParse(x.FirstChequeNumber, out var first) && long.TryParse(x.LastChequeNumber, out var last) && chequeValue >= first && chequeValue <= last);
        if (book is null) throw new InvalidOperationException("This cheque number is not covered by an issued cheque book for the selected account.");
        var chequeWidth = Math.Max(book.FirstChequeNumber.Length, book.LastChequeNumber.Length);
        chequeNumber = chequeValue.ToString($"D{chequeWidth}");
        if (await db.ChequeStopPayments.AnyAsync(x => x.AccountId == accountId && x.ChequeNumber == chequeNumber && x.Status == "Active"))
            throw new InvalidOperationException("Payment stopped: this cheque has an active stop-payment instruction.");
        if (await db.ChequePayments.AnyAsync(x => x.AccountId == accountId && x.ChequeNumber == chequeNumber && x.Status == "Paid"))
            throw new InvalidOperationException("This cheque has already been paid.");
        if (account.Balance < amount) throw new InvalidOperationException("Insufficient account balance.");
        account.Balance -= amount;
        var txn = new BankingTransaction { Reference = Ref("CHQP"), Type = "Cheque Payment", FromAccountId = account.Id, MemberId = account.MemberId, Amount = amount, Description = $"Cheque {chequeNumber} paid to {payeeName.Trim()}", PostedBy = actor };
        db.BankingTransactions.Add(txn); await db.SaveChangesAsync();
        db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = txn.Id, AccountId = account.Id, Debit = amount, Narration = txn.Description });
        var liabilityCode = account.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
        var branchId = await BranchForMemberAsync(account.MemberId);
        await accounting.PostAsync("Cheque Payment", txn.Id, txn.Description,
            [new(liabilityCode, amount, 0m, "Member deposit liability reduced", branchId), new("1000", 0m, amount, "Cheque paid from cash control", branchId)], actor, branchId);
        db.ChequePayments.Add(new ChequePayment { AccountId = account.Id, ChequeNumber = chequeNumber, PayeeName = payeeName.Trim(), Amount = amount, Reference = txn.Reference, ProcessedBy = actor });
        db.AuditLogs.Add(new AuditLog { Actor = actor, Action = "CHEQUE_PAID", Entity = "Cheque", EntityId = chequeNumber, Details = $"Paid ₹{amount:N2} to {payeeName.Trim()} from account {account.AccountNumber}" });
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task IssueChequeBookAsync(int accountId, int leafCount, string firstNumber)
    {
        if (leafCount is < 10 or > 100 || !long.TryParse(firstNumber, out var first) || first < 0) throw new InvalidOperationException("Enter a non-negative numeric cheque number and 10–100 leaves.");
        var account = await db.BankAccounts.FindAsync(accountId) ?? throw new InvalidOperationException("Account not found.");
        if (account.Status != "Active" || account.AccountType != "Current" && account.AccountType != "Savings") throw new InvalidOperationException("Cheque books are available only for active Savings or Current accounts.");
        var last = first + leafCount - 1;
        if (last < first) throw new InvalidOperationException("Cheque number range is invalid.");
        var existing = await db.ChequeBooks.Where(x => x.AccountId == accountId && x.Status == "Issued").ToListAsync();
        if (existing.Any(x => long.TryParse(x.FirstChequeNumber, out var oldFirst) && long.TryParse(x.LastChequeNumber, out var oldLast) && first <= oldLast && last >= oldFirst))
            throw new InvalidOperationException("The cheque number range overlaps an already issued cheque book.");
        var width = Math.Max(firstNumber.Length, last.ToString().Length);
        db.ChequeBooks.Add(new ChequeBook { BookNumber = Ref("CHQ"), AccountId = accountId, LeafCount = leafCount, FirstChequeNumber = first.ToString($"D{width}"), LastChequeNumber = last.ToString($"D{width}") });
        await db.SaveChangesAsync();
    }

    public async Task StopChequeAsync(int accountId, string chequeNumber, string reason, string actor)
    {
        if (string.IsNullOrWhiteSpace(chequeNumber) || string.IsNullOrWhiteSpace(reason)) throw new InvalidOperationException("Cheque number and stop-payment reason are required.");
        if (!await db.BankAccounts.AnyAsync(x => x.Id == accountId)) throw new InvalidOperationException("Account not found.");
        if (!long.TryParse(chequeNumber, out var chequeValue)) throw new InvalidOperationException("Cheque number must be numeric.");
        var books = await db.ChequeBooks.Where(x => x.AccountId == accountId && x.Status == "Issued").ToListAsync();
        var book = books.FirstOrDefault(x => long.TryParse(x.FirstChequeNumber, out var first) && long.TryParse(x.LastChequeNumber, out var last) && chequeValue >= first && chequeValue <= last);
        if (book is null) throw new InvalidOperationException("The cheque number is not part of an issued cheque book for this account.");
        chequeNumber = chequeValue.ToString($"D{Math.Max(book.FirstChequeNumber.Length, book.LastChequeNumber.Length)}");
        if (await db.ChequePayments.AnyAsync(x => x.AccountId == accountId && x.ChequeNumber == chequeNumber && x.Status == "Paid")) throw new InvalidOperationException("A cheque that has already been paid cannot be stopped.");
        if (await db.ChequeStopPayments.AnyAsync(x => x.AccountId == accountId && x.ChequeNumber == chequeNumber && x.Status == "Active")) throw new InvalidOperationException("This cheque already has an active stop instruction.");
        db.ChequeStopPayments.Add(new ChequeStopPayment { AccountId = accountId, ChequeNumber = chequeNumber, Reason = reason.Trim(), RequestedBy = actor });
        await db.SaveChangesAsync();
    }

    public async Task AddEmployeeAsync(string name, string designation, decimal basic, decimal hra, decimal other, decimal pf, decimal tax, int? branchId)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(designation) || basic < 0 || hra < 0 || other < 0 || pf < 0 || tax < 0 || pf + tax > basic + hra + other) throw new InvalidOperationException("Check employee details and salary amounts.");
        if (branchId.HasValue && !await db.Branches.AnyAsync(x => x.Id == branchId.Value && x.Status == "Active")) throw new InvalidOperationException("Select an active branch.");
        db.Employees.Add(new Employee { EmployeeCode = Ref("EMP"), FullName = name.Trim(), Designation = designation.Trim(), BasicSalary = basic, HouseRentAllowance = hra, OtherAllowance = other, ProvidentFund = pf, ProfessionalTax = tax, BranchId = branchId });
        await db.SaveChangesAsync();
    }

    public async Task ApplyLeaveAsync(int employeeId, string leaveType, DateTime from, DateTime to, string? reason)
    {
        if (to.Date < from.Date || (to.Date - from.Date).TotalDays > 365) throw new InvalidOperationException("Choose a valid leave date range.");
        if (leaveType is not ("Casual" or "Sick" or "Earned" or "Privilege" or "Maternity" or "Unpaid")) throw new InvalidOperationException("Choose a supported leave type.");
        if (!await db.Employees.AnyAsync(x => x.Id == employeeId && x.Status == "Active")) throw new InvalidOperationException("Active employee not found.");
        db.EmployeeLeaves.Add(new EmployeeLeave { EmployeeId = employeeId, LeaveType = leaveType, FromDate = from.Date, ToDate = to.Date, Days = (decimal)(to.Date - from.Date).TotalDays + 1, Reason = reason });
        await db.SaveChangesAsync();
    }

    public async Task ReviewLeaveAsync(int id, bool approve)
    {
        var leave = await db.EmployeeLeaves.FindAsync(id) ?? throw new InvalidOperationException("Leave request not found.");
        if (leave.Status != "Pending") throw new InvalidOperationException("Only pending leave requests can be reviewed.");
        leave.Status = approve ? "Approved" : "Rejected"; await db.SaveChangesAsync();
    }

    public async Task<int> ProcessPayrollAsync(string period, string actor)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(period, @"^\d{4}-(0[1-9]|1[0-2])$")) throw new InvalidOperationException("Payroll period must be a valid YYYY-MM month.");
        if (await db.PayrollRuns.AnyAsync(x => x.PeriodKey == period)) throw new InvalidOperationException("Payroll has already been processed for this period.");
        var employees = await db.Employees.Where(x => x.Status == "Active").ToListAsync();
        if (employees.Count == 0) throw new InvalidOperationException("Add active employees before processing payroll.");
        await using var scope = await db.Database.BeginTransactionAsync();
        var periodStart = DateTime.Parse(period + "-01");
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);
        var unpaidLeaves = await db.EmployeeLeaves.AsNoTracking()
            .Where(x => x.LeaveType == "Unpaid" && x.Status == "Approved" && x.FromDate <= periodEnd && x.ToDate >= periodStart)
            .ToListAsync();
        var calculations = employees.Select(employee =>
        {
            var unpaidDays = unpaidLeaves.Where(x => x.EmployeeId == employee.Id).Sum(x =>
            {
                var overlapStart = x.FromDate.Date < periodStart ? periodStart : x.FromDate.Date;
                var overlapEnd = x.ToDate.Date > periodEnd ? periodEnd : x.ToDate.Date;
                return Math.Max(0, (overlapEnd - overlapStart).Days + 1);
            });
            return new { Employee = employee, Calc = PayrollCalculator.Calculate(employee.BasicSalary, employee.HouseRentAllowance, employee.OtherAllowance, employee.ProvidentFund, employee.ProfessionalTax, unpaidDays) };
        }).ToList();
        var gross = calculations.Sum(x => x.Calc.GrossPay);
        var deductions = calculations.Sum(x => x.Calc.TotalDeductions);
        var run = new PayrollRun { PeriodKey = period, ProcessedBy = actor, GrossTotal = gross, DeductionTotal = deductions, NetTotal = calculations.Sum(x => x.Calc.NetPay) };
        db.PayrollRuns.Add(run); await db.SaveChangesAsync();
        foreach (var item in calculations)
            db.Payslips.Add(new Payslip { PayrollRunId = run.Id, EmployeeId = item.Employee.Id, GrossPay = item.Calc.GrossPay, Deductions = item.Calc.TotalDeductions, NetPay = item.Calc.NetPay });
        await db.SaveChangesAsync();
        if (gross > 0)
        {
            var payrollLines = new List<JournalLineInput>();
            foreach (var group in calculations.GroupBy(x => x.Employee.BranchId))
            {
                var branchGross = group.Sum(x => x.Calc.GrossPay);
                var branchStatutory = group.Sum(x => x.Calc.StatutoryDeductions);
                var branchUnpaid = group.Sum(x => x.Calc.UnpaidLeaveDeduction);
                var branchNet = group.Sum(x => x.Calc.NetPay);
                var effectiveExpense = branchGross - branchUnpaid;
                if (effectiveExpense > 0) payrollLines.Add(new("5000", effectiveExpense, 0m, "Net-of-LOP salary expense", group.Key));
                if (branchStatutory > 0) payrollLines.Add(new("2040", 0m, branchStatutory, "Statutory and employee deductions payable", group.Key));
                if (branchNet > 0) payrollLines.Add(new("2020", 0m, branchNet, "Net salary payable", group.Key));
            }
            if (payrollLines.Count >= 2)
                await accounting.PostAsync("Payroll", run.Id, $"Payroll expense accrual for {period}", payrollLines, actor);
        }
        await scope.CommitAsync(); return employees.Count;
    }

    public async Task PayPayslipAsync(int payslipId, string actor)
    {
        await using var scope = await db.Database.BeginTransactionAsync();
        var slip = await db.Payslips.FirstOrDefaultAsync(x => x.Id == payslipId) ?? throw new InvalidOperationException("Payslip not found.");
        if (slip.PaymentStatus == "Paid") throw new InvalidOperationException("Payslip has already been paid.");
        if (slip.NetPay <= 0) throw new InvalidOperationException("Payslip has no positive net payment amount.");
        var employee = await db.Employees.FirstOrDefaultAsync(x => x.Id == slip.EmployeeId) ?? throw new InvalidOperationException("Employee record not found.");
        slip.PaymentStatus = "Paid";
        await accounting.PostAsync("Salary Payment", slip.Id, "Salary paid to employee",
            [new("2020", slip.NetPay, 0m, "Salary payable cleared", employee.BranchId), new("1000", 0m, slip.NetPay, "Cash paid to employee", employee.BranchId)], actor, employee.BranchId);
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task DeclareDividendAsync(string financialYear, decimal rate, string actor)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(financialYear, @"^\d{4}-\d{2}$") || rate < 0 || rate > 100) throw new InvalidOperationException("Enter a valid financial year (YYYY-YY) and dividend percentage.");
        if (await db.ShareDividends.AnyAsync(x => x.FinancialYear == financialYear)) throw new InvalidOperationException("A dividend is already declared for this financial year.");
        var shareRows = await db.ShareTransactions.AsNoTracking().ToListAsync();
        var balances = shareRows.GroupBy(x => x.MemberId).Select(g => new
        {
            MemberId = g.Key,
            Units = g.Sum(x => x.Type is "Purchase" or "Transfer In" ? x.Units : -x.Units),
            Amount = g.Sum(x => x.Type is "Purchase" or "Transfer In" ? x.Amount : -x.Amount)
        }).Where(x => x.Units > 0 && x.Amount > 0).ToList();
        var entitlements = balances.Select(x => new
        {
            x.MemberId, x.Units,
            Dividend = decimal.Round(x.Amount * rate / 100m, 2, MidpointRounding.AwayFromZero)
        }).Where(x => x.Dividend > 0).ToList();
        var total = entitlements.Sum(x => x.Dividend);
        await using var scope = await db.Database.BeginTransactionAsync();
        var dividend = new ShareDividend { FinancialYear = financialYear, DividendRatePercent = rate, TotalDeclared = total };
        db.ShareDividends.Add(dividend); await db.SaveChangesAsync();
        foreach (var item in entitlements)
            db.ShareDividendPayments.Add(new ShareDividendPayment { ShareDividendId = dividend.Id, MemberId = item.MemberId, EligibleUnits = item.Units, Amount = item.Dividend });
        await db.SaveChangesAsync();
        if (total > 0)
        {
            var branchLookup = await db.MemberRegistryProfiles.AsNoTracking().ToDictionaryAsync(x => x.MemberId, x => x.BranchId);
            var lines = new List<JournalLineInput>();
            foreach (var item in entitlements)
            {
                branchLookup.TryGetValue(item.MemberId, out var branchId);
                lines.Add(new("5020", item.Dividend, 0m, "Share dividend expense accrued", branchId));
                lines.Add(new("2060", 0m, item.Dividend, "Share dividend payable", branchId));
            }
            await accounting.PostAsync("Share Dividend Declaration", dividend.Id, $"Share dividend declared for {financialYear}", lines, actor);
        }
        await db.AuditLogs.AddAsync(new AuditLog { Actor = actor, Action = "DECLARE", Entity = "ShareDividend", EntityId = dividend.Id.ToString(), Details = $"Declared ₹{total:N2} for {financialYear}" });
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task<int> PayDividendsAsync(int dividendId, string actor)
    {
        var rows = await db.ShareDividendPayments.Where(x => x.ShareDividendId == dividendId && x.Status == "Pending").ToListAsync();
        var paid = 0;
        foreach (var row in rows)
        {
            var account = await db.BankAccounts.Where(x => x.MemberId == row.MemberId && x.Status == "Active" && x.AccountType == "Savings").OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (account is null || row.Amount <= 0) continue;
            await using var scope = await db.Database.BeginTransactionAsync();
            account.Balance += row.Amount; row.Status = "Paid";
            var txn = new BankingTransaction { Reference = Ref("DIV"), Type = "Share Dividend", ToAccountId = account.Id, MemberId = row.MemberId, Amount = row.Amount, Description = "Share dividend credited", PostedBy = actor };
            db.BankingTransactions.Add(txn); await db.SaveChangesAsync();
            db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = txn.Id, AccountId = account.Id, Credit = row.Amount, Narration = txn.Description });
            var branchId = await BranchForMemberAsync(row.MemberId);
            await accounting.PostAsync("Share Dividend", txn.Id, txn.Description,
                [new("2060", row.Amount, 0m, "Share dividend payable cleared", branchId), new("2000", 0m, row.Amount, "Dividend credited to member savings", branchId)], actor, branchId);
            await db.SaveChangesAsync(); await scope.CommitAsync(); paid++;
        }
        return paid;
    }

    public async Task AddShareClassAsync(string name, decimal faceValue)
    {
        if (string.IsNullOrWhiteSpace(name) || faceValue <= 0) throw new InvalidOperationException("Enter a share class name and positive face value.");
        db.ShareClasses.Add(new ShareClass { Name = name.Trim(), FaceValue = faceValue }); await db.SaveChangesAsync();
    }

    public async Task IssueShareCertificateAsync(int memberId, int shareClassId, decimal units)
    {
        if (units <= 0) throw new InvalidOperationException("Certificate units must be positive.");
        if (!await db.Members.AnyAsync(x => x.Id == memberId && x.Status == "Active")) throw new InvalidOperationException("Active member not found.");
        if (!await db.ShareClasses.AnyAsync(x => x.Id == shareClassId && x.IsActive)) throw new InvalidOperationException("Active share class not found.");
        var rows = await db.ShareTransactions.Where(x => x.MemberId == memberId).ToListAsync();
        var held = rows.Sum(x => x.Type is "Purchase" or "Transfer In" ? x.Units : -x.Units);
        var certified = await db.ShareCertificates.Where(x => x.MemberId == memberId && x.Status == "Issued").SumAsync(x => (decimal?)x.Units) ?? 0m;
        if (units > held - certified) throw new InvalidOperationException("There are not enough uncertificated shares for this certificate.");
        db.ShareCertificates.Add(new ShareCertificate { CertificateNumber = Ref("CERT"), MemberId = memberId, ShareClassId = shareClassId, Units = units });
        await db.SaveChangesAsync();
    }

    public async Task RequestShareTransferAsync(int fromMemberId, int toMemberId, decimal units, string actor)
    {
        if (fromMemberId == toMemberId || units <= 0) throw new InvalidOperationException("Select two different members and positive share units.");
        if (!await db.Members.AnyAsync(x => x.Id == fromMemberId && x.Status == "Active") || !await db.Members.AnyAsync(x => x.Id == toMemberId && x.Status == "Active")) throw new InvalidOperationException("Both members must be active.");
        var rows = await db.ShareTransactions.Where(x => x.MemberId == fromMemberId).ToListAsync();
        var held = rows.Sum(x => x.Type is "Purchase" or "Transfer In" ? x.Units : -x.Units);
        var reserved = await db.ShareTransfers.Where(x => x.FromMemberId == fromMemberId && x.Status == "Pending").SumAsync(x => (decimal?)x.Units) ?? 0m;
        if (held - reserved < units) throw new InvalidOperationException("Insufficient transferable share units.");
        db.ShareTransfers.Add(new ShareTransfer { FromMemberId = fromMemberId, ToMemberId = toMemberId, Units = units, RequestedBy = actor }); await db.SaveChangesAsync();
    }

    public async Task ReviewShareTransferAsync(int transferId, bool approve, string actor)
    {
        await using var scope = await db.Database.BeginTransactionAsync();
        var transfer = await db.ShareTransfers.FirstOrDefaultAsync(x => x.Id == transferId) ?? throw new InvalidOperationException("Share transfer request not found.");
        if (transfer.Status != "Pending") throw new InvalidOperationException("Only pending transfers can be reviewed.");
        transfer.ReviewedBy = actor; transfer.ReviewedAt = DateTime.UtcNow; transfer.Status = approve ? "Approved" : "Rejected";
        if (approve)
        {
            var rows = await db.ShareTransactions.Where(x => x.MemberId == transfer.FromMemberId).ToListAsync();
            var held = rows.Sum(x => x.Type is "Purchase" or "Transfer In" ? x.Units : -x.Units);
            if (held < transfer.Units) throw new InvalidOperationException("Share balance changed; transfer cannot be approved.");
            var latestPrice = rows.OrderByDescending(x => x.CreatedAt).Select(x => (decimal?)x.UnitPrice).FirstOrDefault() ?? 0m;
            var value = decimal.Round(latestPrice * transfer.Units, 2);
            db.ShareTransactions.Add(new ShareTransaction { MemberId = transfer.FromMemberId, Type = "Transfer Out", Units = transfer.Units, UnitPrice = latestPrice, Amount = value, Reference = Ref("SHTO"), RecordedBy = actor });
            db.ShareTransactions.Add(new ShareTransaction { MemberId = transfer.ToMemberId, Type = "Transfer In", Units = transfer.Units, UnitPrice = latestPrice, Amount = value, Reference = Ref("SHTI"), RecordedBy = actor });
        }
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task AddServiceChargeRuleAsync(string name, string accountType, decimal fixedAmount, decimal percent)
    {
        if (string.IsNullOrWhiteSpace(name) || fixedAmount < 0 || percent < 0 || percent > 100) throw new InvalidOperationException("Check service charge rule values.");
        db.ServiceChargeRules.Add(new ServiceChargeRule { Name = name.Trim(), AppliesToAccountType = accountType, FixedAmount = fixedAmount, PercentageRate = percent });
        await db.SaveChangesAsync();
    }

    public async Task<int> ApplyServiceChargeAsync(int ruleId, string actor)
    {
        var rule = await db.ServiceChargeRules.FindAsync(ruleId) ?? throw new InvalidOperationException("Charge rule not found.");
        if (!rule.IsActive) throw new InvalidOperationException("This charge rule is inactive.");
        var accounts = await db.BankAccounts.Where(x => x.Status == "Active" && (rule.AppliesToAccountType == "All" || x.AccountType == rule.AppliesToAccountType)).ToListAsync();
        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var nextMonth = monthStart.AddMonths(1);
        var alreadyCharged = await db.ServiceChargePostings.Where(x => x.ServiceChargeRuleId == ruleId && x.PostedAt >= monthStart && x.PostedAt < nextMonth).Select(x => x.AccountId).ToListAsync();
        var count = 0;
        foreach (var a in accounts)
        {
            if (alreadyCharged.Contains(a.Id)) continue;
            var amount = decimal.Round(rule.FixedAmount + a.Balance * rule.PercentageRate / 100m, 2);
            if (amount <= 0 || a.Balance < amount) continue;
            await using var scope = await db.Database.BeginTransactionAsync();
            a.Balance -= amount;
            var txn = new BankingTransaction { Reference = Ref("FEE"), Type = "Service Charge", FromAccountId = a.Id, MemberId = a.MemberId, Amount = amount, Description = rule.Name, PostedBy = actor };
            db.BankingTransactions.Add(txn); await db.SaveChangesAsync();
            db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = txn.Id, AccountId = a.Id, Debit = amount, Narration = rule.Name });
            db.ServiceChargePostings.Add(new ServiceChargePosting { ServiceChargeRuleId = ruleId, AccountId = a.Id, Reference = txn.Reference, Amount = amount });
            var code = a.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
            var branchId = await BranchForMemberAsync(a.MemberId);
            await accounting.PostAsync("Service Charge", txn.Id, rule.Name,
                [new(code, amount, 0m, "Account service charge", branchId), new("4010", 0m, amount, "Service charge income", branchId)], actor, branchId);
            await db.SaveChangesAsync(); await scope.CommitAsync(); count++;
        }
        return count;
    }

    public async Task RecordDailyCollectionAsync(int memberId, int accountId, int? agentId, decimal amount, string mode, string actor)
    {
        if (amount <= 0) throw new InvalidOperationException("Collection amount must be positive.");
        var normalizedMode = mode switch
        {
            "UPI Reference" => "UPI",
            "Device" => "Cash",
            _ => mode
        };
        if (normalizedMode is not ("Cash" or "UPI" or "Bank Transfer")) throw new InvalidOperationException("Choose Cash, UPI, UPI Reference, Device or Bank Transfer as the collection mode.");
        if (agentId.HasValue && !await db.Employees.AnyAsync(x => x.Id == agentId.Value && x.Status == "Active")) throw new InvalidOperationException("Select an active collection agent.");
        var account = await db.BankAccounts.FirstOrDefaultAsync(x => x.Id == accountId && x.MemberId == memberId && x.Status == "Active") ?? throw new InvalidOperationException("Choose an active account belonging to this member.");
        await using var scope = await db.Database.BeginTransactionAsync();
        account.Balance += amount;
        var txn = new BankingTransaction { Reference = Ref("COL"), Type = "Daily Collection", ToAccountId = accountId, MemberId = memberId, Amount = amount, Description = $"Daily collection ({normalizedMode})", PostedBy = actor };
        db.BankingTransactions.Add(txn); await db.SaveChangesAsync();
        db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = txn.Id, AccountId = accountId, Credit = amount, Narration = txn.Description });
        db.DailyCollections.Add(new DailyCollection { MemberId = memberId, AccountId = accountId, AgentEmployeeId = agentId, Amount = amount, CollectionMode = normalizedMode, ReceiptNumber = txn.Reference });
        var code = account.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
        var branchId = await BranchForMemberAsync(memberId);
        var debitCode = normalizedMode is "UPI" or "Bank Transfer" ? "1010" : "1000";
        var debitLabel = debitCode == "1010" ? "Field collection received in bank" : "Field collection cash received";
        await accounting.PostAsync("Daily Collection", txn.Id, txn.Description,
            [new(debitCode, amount, 0m, debitLabel, branchId), new(code, 0m, amount, "Member deposit", branchId)], actor, branchId);
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task CalculateCommissionAsync(int employeeId, string period, decimal rate, string actor)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(x => x.Id == employeeId);
        if (employee is null || employee.Status != "Active" || rate < 0 || rate > 50) throw new InvalidOperationException("Select an active employee and a valid commission rate.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(period, @"^\d{4}-(0[1-9]|1[0-2])$")) throw new InvalidOperationException("Commission period must be YYYY-MM.");
        if (await db.AgentCommissions.AnyAsync(x => x.EmployeeId == employeeId && x.PeriodKey == period)) throw new InvalidOperationException("Commission has already been calculated for this employee and period.");
        var from = DateTime.Parse(period + "-01"); var to = from.AddMonths(1);
        var total = await db.DailyCollections.Where(x => x.AgentEmployeeId == employeeId && x.CollectedAt >= from && x.CollectedAt < to && x.Status == "Collected").SumAsync(x => (decimal?)x.Amount) ?? 0m;
        var amount = decimal.Round(total * rate / 100m, 2);
        await using var scope = await db.Database.BeginTransactionAsync();
        db.AgentCommissions.Add(new AgentCommission { EmployeeId = employeeId, PeriodKey = period, CollectionTotal = total, CommissionRatePercent = rate, CommissionAmount = amount });
        await db.SaveChangesAsync();
        if (amount > 0) await accounting.PostAsync("Agent Commission", null, $"Agent commission for {period}",
            [new("5030", amount, 0m, "Collection commission expense", employee.BranchId), new("2050", 0m, amount, "Agent commission payable", employee.BranchId)], actor, employee.BranchId);
        await scope.CommitAsync();
    }

    public async Task PlaceInvestmentAsync(string instrumentType, string institution, string instrumentReference, decimal principal, decimal rate, DateTime startDate, DateTime? maturityDate, int? branchId, string fundingAccountCode, string actor)
    {
        if (string.IsNullOrWhiteSpace(institution) || principal <= 0 || rate < 0 || rate > 30 || (maturityDate.HasValue && maturityDate.Value.Date < startDate.Date))
            throw new InvalidOperationException("Check the institution, principal, interest rate and maturity date.");
        if (fundingAccountCode is not ("1000" or "1010")) throw new InvalidOperationException("Choose Cash in Hand or Bank Current Account as the funding source.");
        if (branchId.HasValue && !await db.Branches.AnyAsync(x => x.Id == branchId.Value && x.Status == "Active")) throw new InvalidOperationException("Select an active branch.");
        await using var scope = await db.Database.BeginTransactionAsync();
        var holding = new InvestmentHolding { InvestmentNumber = Ref("INV"), InstrumentType = (instrumentType ?? "Deposit").Trim(), InstitutionName = institution.Trim(), InstrumentReference = (instrumentReference ?? string.Empty).Trim(), PrincipalAmount = principal, AnnualInterestRate = rate, StartDate = startDate.Date, LastInterestDate = startDate.Date, MaturityDate = maturityDate?.Date, FundingAccountCode = fundingAccountCode, BranchId = branchId };
        db.Investments.Add(holding); await db.SaveChangesAsync();
        await accounting.PostAsync("Investment Placement", holding.Id, $"Investment placed with {holding.InstitutionName}", [new("1300", principal, 0m, "Investment principal recognised", branchId), new(fundingAccountCode, 0m, principal, "Cash / bank funds used", branchId)], actor, branchId, startDate);
        db.AuditLogs.Add(new AuditLog { Actor = actor, Action = "PLACE", Entity = "Investment", EntityId = holding.Id.ToString(), Details = $"Placed ₹{principal:N2} with {holding.InstitutionName}" });
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task<int> AccrueInvestmentInterestAsync(string actor)
    {
        var items = await db.Investments.Where(x => x.Status == "Active" && x.AnnualInterestRate > 0).ToListAsync();
        var count = 0;
        foreach (var item in items)
        {
            var today = DateTime.UtcNow.Date;
            var accrualThrough = item.MaturityDate.HasValue && item.MaturityDate.Value.Date < today ? item.MaturityDate.Value.Date : today;
            var days = Math.Max(0, (accrualThrough - item.LastInterestDate.Date).Days);
            if (days == 0) continue;
            var interest = decimal.Round(item.PrincipalAmount * item.AnnualInterestRate / 100m * days / 365m, 2, MidpointRounding.AwayFromZero);
            item.LastInterestDate = accrualThrough;
            if (interest <= 0) { await db.SaveChangesAsync(); continue; }
            await using var scope = await db.Database.BeginTransactionAsync();
            item.InterestAccrued += interest;
            await accounting.PostAsync("Investment Interest Accrual", item.Id, $"Interest accrued for investment {item.InvestmentNumber}", [new("1200", interest, 0m, "Interest receivable on investments", item.BranchId), new("4000", 0m, interest, "Investment interest income", item.BranchId)], actor, item.BranchId);
            db.AuditLogs.Add(new AuditLog { Actor = actor, Action = "ACCRUE_INTEREST", Entity = "Investment", EntityId = item.Id.ToString(), Details = $"Accrued ₹{interest:N2} for {days} days" });
            await db.SaveChangesAsync(); await scope.CommitAsync(); count++;
        }
        return count;
    }

    public async Task RedeemInvestmentAsync(int id, string actor)
    {
        await using var scope = await db.Database.BeginTransactionAsync();
        var item = await db.Investments.FirstOrDefaultAsync(x => x.Id == id) ?? throw new InvalidOperationException("Investment not found.");
        if (item.Status != "Active") throw new InvalidOperationException("Only active investments can be redeemed.");
        var today = DateTime.UtcNow.Date;
        var accrualThrough = item.MaturityDate.HasValue && item.MaturityDate.Value.Date < today ? item.MaturityDate.Value.Date : today;
        var days = Math.Max(0, (accrualThrough - item.LastInterestDate.Date).Days);
        var additionalInterest = decimal.Round(item.PrincipalAmount * item.AnnualInterestRate / 100m * days / 365m, 2, MidpointRounding.AwayFromZero);
        var accrued = item.InterestAccrued + additionalInterest;
        if (additionalInterest > 0)
        {
            await accounting.PostAsync("Investment Interest Accrual", item.Id, $"Final interest accrual for {item.InvestmentNumber}", [new("1200", additionalInterest, 0m, "Interest receivable on investments", item.BranchId), new("4000", 0m, additionalInterest, "Investment interest income", item.BranchId)], actor, item.BranchId);
            item.InterestAccrued += additionalInterest;
        }
        var lines = new List<JournalLineInput>
        {
            new(item.FundingAccountCode, item.PrincipalAmount + accrued, 0m, "Redemption proceeds received", item.BranchId),
            new("1300", 0m, item.PrincipalAmount, "Investment principal derecognised", item.BranchId)
        };
        if (accrued > 0) lines.Add(new("1200", 0m, accrued, "Investment interest receivable settled", item.BranchId));
        await accounting.PostAsync("Investment Redemption", item.Id, $"Investment redeemed from {item.InstitutionName}", lines, actor, item.BranchId);
        item.Status = "Redeemed"; item.LastInterestDate = accrualThrough;
        db.AuditLogs.Add(new AuditLog { Actor = actor, Action = "REDEEM", Entity = "Investment", EntityId = id.ToString(), Details = $"Redeemed principal ₹{item.PrincipalAmount:N2}; interest ₹{accrued:N2}" });
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task AddBranchAsync(string code, string name, string address, string? ifsc, bool headOffice)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Branch code and name are required.");
        if (headOffice && await db.Branches.AnyAsync(x => x.IsHeadOffice && x.Status == "Active"))
            throw new InvalidOperationException("An active Head Office branch already exists.");
        db.Branches.Add(new Branch { Code = code.Trim().ToUpperInvariant(), Name = name.Trim(), Address = (address ?? string.Empty).Trim(), IfscCode = ifsc?.Trim().ToUpperInvariant(), IsHeadOffice = headOffice });
        await db.SaveChangesAsync();
    }

    public async Task PayAgentCommissionAsync(int commissionId, string fundingAccountCode, string actor)
    {
        if (fundingAccountCode is not ("1000" or "1010")) throw new InvalidOperationException("Choose Cash in Hand or Bank Current Account.");
        await using var scope = await db.Database.BeginTransactionAsync();
        var commission = await db.AgentCommissions.FirstOrDefaultAsync(x => x.Id == commissionId) ?? throw new InvalidOperationException("Commission record not found.");
        if (commission.Status == "Paid") throw new InvalidOperationException("This commission has already been paid.");
        if (commission.CommissionAmount <= 0) throw new InvalidOperationException("Commission amount must be positive.");
        var employee = await db.Employees.FirstOrDefaultAsync(x => x.Id == commission.EmployeeId) ?? throw new InvalidOperationException("Agent employee record not found.");
        commission.Status = "Paid";
        await accounting.PostAsync("Agent Commission Payment", commission.Id, $"Agent commission payout for {commission.PeriodKey}",
            [new("2050", commission.CommissionAmount, 0m, "Agent commission payable cleared", employee.BranchId), new(fundingAccountCode, 0m, commission.CommissionAmount, "Commission paid to agent", employee.BranchId)], actor, employee.BranchId);
        db.AuditLogs.Add(new AuditLog { Actor = actor, Action = "PAY_COMMISSION", Entity = "AgentCommission", EntityId = commission.Id.ToString(), Details = $"Paid ₹{commission.CommissionAmount:N2} for {commission.PeriodKey}" });
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task TransferBetweenBranchesAsync(int from, int to, decimal amount, string actor)
    {
        if (from == to || amount <= 0) throw new InvalidOperationException("Choose two different branches and a positive amount.");
        if (!await db.Branches.AnyAsync(x => x.Id == from && x.Status == "Active") || !await db.Branches.AnyAsync(x => x.Id == to && x.Status == "Active")) throw new InvalidOperationException("Both branches must be active.");
        await using var scope = await db.Database.BeginTransactionAsync();
        var reference = Ref("IBT");
        db.InterBranchTransfers.Add(new InterBranchTransfer { FromBranchId = from, ToBranchId = to, Amount = amount, Reference = reference, CreatedBy = actor });
        await db.SaveChangesAsync();
        await accounting.PostAsync("Inter-Branch Transfer", null, reference,
            [new("2030", amount, 0m, "Due from receiving branch", to), new("2030", 0m, amount, "Due to sending branch", from)], actor);
        await scope.CommitAsync();
    }

    public async Task QueueExternalPaymentAsync(int fromAccountId, string rail, string beneficiary, string beneficiaryAccount, string ifsc, decimal amount, string actor)
    {
        if (rail is not ("NEFT" or "RTGS" or "IMPS" or "ATM" or "Internet Banking")) throw new InvalidOperationException("Select a supported channel.");
        if (amount <= 0 || string.IsNullOrWhiteSpace(beneficiary) || string.IsNullOrWhiteSpace(beneficiaryAccount) || string.IsNullOrWhiteSpace(ifsc)) throw new InvalidOperationException("Complete the beneficiary and amount fields.");
        if (!await db.BankAccounts.AnyAsync(x => x.Id == fromAccountId && x.Status == "Active")) throw new InvalidOperationException("An active source account is required.");
        db.ExternalPaymentInstructions.Add(new ExternalPaymentInstruction { Rail = rail, FromAccountId = fromAccountId, BeneficiaryName = beneficiary.Trim(), BeneficiaryAccount = beneficiaryAccount.Trim(), IfscCode = ifsc.Trim().ToUpperInvariant(), Amount = amount, Reference = Ref("EXT"), RequestedBy = actor });
        await db.SaveChangesAsync();
    }

    public async Task RegisterDeviceAsync(string serial, string name, int? branchId, string channel)
    {
        if (string.IsNullOrWhiteSpace(serial) || string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Device serial and name are required.");
        if (branchId.HasValue && !await db.Branches.AnyAsync(x => x.Id == branchId.Value && x.Status == "Active")) throw new InvalidOperationException("Select an active branch for this device.");
        db.BankCollectionDevices.Add(new BankCollectionDevice { DeviceSerial = serial.Trim(), DeviceName = name.Trim(), BranchId = branchId, Channel = channel });
        await db.SaveChangesAsync();
    }

    private Task<int?> BranchForMemberAsync(int memberId) =>
        db.MemberRegistryProfiles.Where(x => x.MemberId == memberId).Select(x => x.BranchId).FirstOrDefaultAsync();
}
