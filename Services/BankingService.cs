using BankingManagementSystem.Data;
using BankingManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace BankingManagementSystem.Services;

public class BankingService(BankingDbContext db, AccountingService accounting)
{
    public async Task<Member> CreateMemberAsync(string fullName, string? phone, string? email, string? address, string? identityNumber, string actor)
    {
        if (string.IsNullOrWhiteSpace(fullName)) throw new InvalidOperationException("Member name is required.");
        var member = new Member
        {
            MemberNumber = $"MBR-{DateTime.UtcNow:yyMMdd}-{RandomNumberGenerator.GetInt32(100000, 999999)}",
            FullName = fullName.Trim(), Phone = Clean(phone), Email = Clean(email), Address = Clean(address), IdentityNumber = Clean(identityNumber)
        };
        db.Members.Add(member);
        await db.SaveChangesAsync();
        await AuditAsync(actor, "CREATE", "Member", member.Id.ToString(), $"Created member {member.MemberNumber}");
        return member;
    }

    public async Task UpdateMemberAsync(int id, string fullName, string? phone, string? email, string? address, string? status, string actor)
    {
        var member = await db.Members.FindAsync(id) ?? throw new InvalidOperationException("Member was not found.");
        if (string.IsNullOrWhiteSpace(fullName)) throw new InvalidOperationException("Member name is required.");
        member.FullName = fullName.Trim(); member.Phone = Clean(phone); member.Email = Clean(email); member.Address = Clean(address);
        if (status is "Active" or "Inactive") member.Status = status;
        await db.SaveChangesAsync();
        await AuditAsync(actor, "UPDATE", "Member", id.ToString(), $"Updated member {member.MemberNumber}");
    }

    public async Task<BankAccount> CreateAccountAsync(int memberId, string accountType, string actor)
    {
        var member = await db.Members.FindAsync(memberId) ?? throw new InvalidOperationException("Select a valid member.");
        if (member.Status != "Active") throw new InvalidOperationException("An account cannot be opened for an inactive member.");
        var validTypes = new[] { "Savings", "Current", "Recurring Deposit", "Fixed Deposit" };
        if (!validTypes.Contains(accountType)) throw new InvalidOperationException("Choose a valid account type.");
        var account = new BankAccount { AccountNumber = NewAccountNumber(), MemberId = memberId, AccountType = accountType, Balance = 0m };
        db.BankAccounts.Add(account);
        await db.SaveChangesAsync();
        await AuditAsync(actor, "CREATE", "Account", account.Id.ToString(), $"Opened {accountType} account {account.AccountNumber}");
        return account;
    }

    public async Task SetAccountStatusAsync(int id, string status, string actor)
    {
        if (status is not ("Active" or "Frozen" or "Closed")) throw new InvalidOperationException("Invalid account status.");
        var account = await db.BankAccounts.FindAsync(id) ?? throw new InvalidOperationException("Account was not found.");
        if (account.Status == "Closed" && status != "Closed") throw new InvalidOperationException("A closed account cannot be reactivated. Open a new account instead.");
        if (status == "Closed" && account.Balance != 0m) throw new InvalidOperationException("An account can only be closed when its balance is zero.");
        account.Status = status;
        await db.SaveChangesAsync();
        await AuditAsync(actor, "STATUS", "Account", id.ToString(), $"Changed account status to {status}");
    }

    public Task<BankingTransaction> DepositAsync(int accountId, decimal amount, string description, string actor)
        => PostAccountTransactionAsync(accountId, amount, "Deposit", description, actor, true);

    public Task<BankingTransaction> WithdrawAsync(int accountId, decimal amount, string description, string actor)
        => PostAccountTransactionAsync(accountId, amount, "Withdrawal", description, actor, false);

    private async Task<BankingTransaction> PostAccountTransactionAsync(int accountId, decimal amount, string type, string description, string actor, bool isCredit)
    {
        ValidateAmount(amount);
        await using var transactionScope = await db.Database.BeginTransactionAsync();
        var account = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == accountId)
            ?? throw new InvalidOperationException("Account was not found.");
        EnsureAccountCanTransact(account);
        if (!isCredit && account.Balance < amount) throw new InvalidOperationException("Insufficient available balance.");
        account.Balance = isCredit ? account.Balance + amount : account.Balance - amount;
        var entry = new BankingTransaction
        {
            Reference = NewReference("TXN"), Type = type, ToAccountId = isCredit ? account.Id : null,
            FromAccountId = isCredit ? null : account.Id, MemberId = account.MemberId,
            Amount = amount, Description = string.IsNullOrWhiteSpace(description) ? type : description.Trim(), PostedBy = actor
        };
        db.BankingTransactions.Add(entry);
        await db.SaveChangesAsync();
        db.LedgerEntries.Add(new LedgerEntry
        {
            BankingTransactionId = entry.Id, AccountId = account.Id,
            Debit = isCredit ? 0m : amount, Credit = isCredit ? amount : 0m,
            Narration = entry.Description
        });
        var depositCode = account.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
        var branchId = await BranchForMemberAsync(account.MemberId);
        var cashLines = isCredit
            ? new[] { new JournalLineInput("1000", amount, 0m, "Cash received", branchId), new JournalLineInput(depositCode, 0m, amount, "Member deposit liability", branchId) }
            : new[] { new JournalLineInput(depositCode, amount, 0m, "Member deposit liability", branchId), new JournalLineInput("1000", 0m, amount, "Cash paid", branchId) };
        await accounting.PostAsync(type, entry.Id, entry.Description, cashLines, actor, branchId);
        AddAudit(actor, "POST", "Transaction", entry.Id.ToString(), $"{type} of {amount:C} for account {account.AccountNumber}");
        await db.SaveChangesAsync();
        await transactionScope.CommitAsync();
        return entry;
    }

    public async Task<BankingTransaction> TransferAsync(int fromId, int toId, decimal amount, string description, string actor, string type = "Transfer")
    {
        ValidateAmount(amount);
        if (fromId == toId) throw new InvalidOperationException("Source and destination accounts must be different.");
        await using var transactionScope = await db.Database.BeginTransactionAsync();
        var from = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == fromId) ?? throw new InvalidOperationException("Source account was not found.");
        var to = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == toId) ?? throw new InvalidOperationException("Destination account was not found.");
        EnsureAccountCanTransact(from); EnsureAccountCanTransact(to);
        if (from.Balance < amount) throw new InvalidOperationException("Insufficient available balance in the source account.");
        from.Balance -= amount; to.Balance += amount;
        var entry = new BankingTransaction
        {
            Reference = NewReference("TXN"), Type = type, FromAccountId = from.Id, ToAccountId = to.Id,
            MemberId = from.MemberId, Amount = amount, Description = string.IsNullOrWhiteSpace(description) ? type : description.Trim(), PostedBy = actor
        };
        db.BankingTransactions.Add(entry);
        await db.SaveChangesAsync();
        db.LedgerEntries.AddRange(
            new LedgerEntry { BankingTransactionId = entry.Id, AccountId = from.Id, Debit = amount, Credit = 0m, Narration = entry.Description },
            new LedgerEntry { BankingTransactionId = entry.Id, AccountId = to.Id, Debit = 0m, Credit = amount, Narration = entry.Description });
        var fromCode = from.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
        var toCode = to.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
        var fromBranchId = await BranchForMemberAsync(from.MemberId);
        var toBranchId = await BranchForMemberAsync(to.MemberId);
        await accounting.PostAsync(type, entry.Id, entry.Description,
            [new(fromCode, amount, 0m, "Transfer from member deposit liability", fromBranchId), new(toCode, 0m, amount, "Transfer to member deposit liability", toBranchId)], actor);
        AddAudit(actor, "POST", "Transaction", entry.Id.ToString(), $"{type} of {amount:C} from {from.AccountNumber} to {to.AccountNumber}");
        await db.SaveChangesAsync();
        await transactionScope.CommitAsync();
        return entry;
    }

    public async Task<BankingTransaction> ReverseTransactionAsync(long transactionId, string reason, string actor)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new InvalidOperationException("A reason is required for a transaction reversal.");
        if (reason.Length > 250) throw new InvalidOperationException("The reversal reason must be 250 characters or fewer.");
        await using var scope = await db.Database.BeginTransactionAsync();
        var original = await db.BankingTransactions
            .Include(x => x.FromAccount).ThenInclude(x => x!.Member)
            .Include(x => x.ToAccount).ThenInclude(x => x!.Member)
            .FirstOrDefaultAsync(x => x.Id == transactionId)
            ?? throw new InvalidOperationException("Transaction was not found.");
        if (original.IsReversed || original.Status == "Reversed") throw new InvalidOperationException("This transaction has already been reversed.");
        if (original.Type is "Loan Disbursement" or "Loan Repayment" or "Reversal")
            throw new InvalidOperationException("Loan transactions and reversal entries cannot be reversed using this operation.");

        BankAccount? debitAccount = null;
        BankAccount? creditAccount = null;
        if (original.FromAccountId.HasValue && original.ToAccountId.HasValue)
        {
            debitAccount = original.ToAccount ?? throw new InvalidOperationException("Original destination account was not found.");
            creditAccount = original.FromAccount ?? throw new InvalidOperationException("Original source account was not found.");
        }
        else if (original.ToAccountId.HasValue)
        {
            debitAccount = original.ToAccount ?? throw new InvalidOperationException("Original destination account was not found.");
        }
        else if (original.FromAccountId.HasValue)
        {
            creditAccount = original.FromAccount ?? throw new InvalidOperationException("Original source account was not found.");
        }
        else throw new InvalidOperationException("This transaction does not have a linked account to reverse.");

        if (debitAccount is not null)
        {
            EnsureAccountCanTransact(debitAccount);
            if (debitAccount.Balance < original.Amount) throw new InvalidOperationException("The destination account does not have enough available balance to reverse this transaction.");
            debitAccount.Balance -= original.Amount;
        }
        if (creditAccount is not null)
        {
            EnsureAccountCanTransact(creditAccount);
            creditAccount.Balance += original.Amount;
        }

        var reversal = new BankingTransaction
        {
            Reference = NewReference("REV"), Type = "Reversal", FromAccountId = debitAccount?.Id,
            ToAccountId = creditAccount?.Id, MemberId = original.MemberId, Amount = original.Amount,
            Description = $"Reversal of {original.Reference}: {reason.Trim()}", PostedBy = actor, ReversalOfId = original.Id
        };
        original.IsReversed = true; original.Status = "Reversed";
        db.BankingTransactions.Add(reversal);
        await db.SaveChangesAsync();
        if (debitAccount is not null)
            db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = reversal.Id, AccountId = debitAccount.Id, Debit = original.Amount, Narration = reversal.Description });
        if (creditAccount is not null)
            db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = reversal.Id, AccountId = creditAccount.Id, Credit = original.Amount, Narration = reversal.Description });
        var originalJournal = await db.JournalEntries.FirstOrDefaultAsync(x => x.SourceType == original.Type && x.SourceId == original.Id && x.Status == "Posted");
        if (originalJournal is not null)
        {
            originalJournal.Status = "Reversed";
            var originalLines = await (from line in db.JournalLines join chart in db.ChartOfAccounts on line.ChartOfAccountId equals chart.Id where line.JournalEntryId == originalJournal.Id select new { chart.Code, line.Debit, line.Credit, line.Narration, line.BranchId }).ToListAsync();
            await accounting.PostAsync("Reversal", reversal.Id, reversal.Description,
                originalLines.Select(x => new JournalLineInput(x.Code, x.Credit, x.Debit, "Reversal: " + x.Narration, x.BranchId)), actor);
        }
        AddAudit(actor, "REVERSE", "Transaction", original.Id.ToString(), $"Reversed {original.Reference}; reversal reference {reversal.Reference}; reason: {reason.Trim()}");
        await db.SaveChangesAsync();
        await scope.CommitAsync();
        return reversal;
    }

    public async Task<ShareTransaction> RecordShareAsync(int memberId, string type, decimal units, decimal unitPrice, string actor)
    {
        ValidateAmount(units); ValidateAmount(unitPrice);
        if (type is not ("Purchase" or "Redemption")) throw new InvalidOperationException("Invalid share transaction type.");
        var member = await db.Members.FindAsync(memberId) ?? throw new InvalidOperationException("Member was not found.");
        if (member.Status != "Active") throw new InvalidOperationException("Shares can only be recorded for active members.");
        var roundedUnits = decimal.Round(units, 2, MidpointRounding.AwayFromZero);
        var roundedPrice = decimal.Round(unitPrice, 2, MidpointRounding.AwayFromZero);
        var amount = decimal.Round(roundedUnits * roundedPrice, 2, MidpointRounding.AwayFromZero);
        if (roundedUnits <= 0 || roundedPrice <= 0 || amount <= 0) throw new InvalidOperationException("Share units, price and total must be positive after currency rounding.");
        await using var scope = await db.Database.BeginTransactionAsync();
        var existing = await db.ShareTransactions.Where(x => x.MemberId == memberId).ToListAsync();
        var heldUnits = existing.Sum(x => x.Type is "Purchase" or "Transfer In" ? x.Units : -x.Units);
        if (type == "Redemption" && heldUnits < roundedUnits) throw new InvalidOperationException("The member does not hold enough shares for this redemption.");
        var row = new ShareTransaction
        {
            MemberId = memberId, Type = type, Units = roundedUnits, UnitPrice = roundedPrice,
            Amount = amount, Reference = NewReference("SHR"), RecordedBy = actor
        };
        db.ShareTransactions.Add(row);
        await db.SaveChangesAsync();
        var branchId = await BranchForMemberAsync(memberId);
        if (type == "Purchase")
            await accounting.PostAsync("Share Purchase", row.Id, $"Share purchase for member {member.MemberNumber}", [new("1000", row.Amount, 0m, "Share capital received", branchId), new("3000", 0m, row.Amount, "Share capital issued", branchId)], actor, branchId);
        else
            await accounting.PostAsync("Share Redemption", row.Id, $"Share redemption for member {member.MemberNumber}", [new("3000", row.Amount, 0m, "Share capital redeemed", branchId), new("1000", 0m, row.Amount, "Redemption paid", branchId)], actor, branchId);
        await AuditAsync(actor, type.ToUpperInvariant(), "Share", row.Id.ToString(), $"{type} of {roundedUnits} shares for {member.MemberNumber}");
        await scope.CommitAsync();
        return row;
    }

    public async Task<Loan> ApplyForLoanAsync(int memberId, int accountId, decimal principal, double rate, int termMonths, string purpose, string actor)
    {
        ValidateAmount(principal);
        if (rate < 0 || rate > LoanCalculator.MaxAnnualInterestRate) throw new InvalidOperationException($"Annual interest rate must be between 0 and {LoanCalculator.MaxAnnualInterestRate}.");
        if (termMonths < 1 || termMonths > LoanCalculator.MaxTermMonths) throw new InvalidOperationException($"Loan term must be between 1 and {LoanCalculator.MaxTermMonths} months.");
        var account = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == accountId)
            ?? throw new InvalidOperationException("Choose a valid disbursement account.");
        if (account.MemberId != memberId) throw new InvalidOperationException("The disbursement account must belong to the selected member.");
        EnsureAccountCanTransact(account);
        var loan = new Loan
        {
            LoanNumber = NewReference("LN"), MemberId = memberId, DisbursementAccountId = accountId,
            Principal = principal, AnnualInterestRate = rate, TermMonths = termMonths,
            Purpose = string.IsNullOrWhiteSpace(purpose) ? "General purpose" : purpose.Trim()
        };
        db.Loans.Add(loan);
        await db.SaveChangesAsync();
        await AuditAsync(actor, "APPLY", "Loan", loan.Id.ToString(), $"Loan application {loan.LoanNumber} for {principal:C}");
        return loan;
    }

    public async Task DecideLoanAsync(int loanId, bool approve, string actor)
    {
        var loan = await db.Loans.FindAsync(loanId) ?? throw new InvalidOperationException("Loan application was not found.");
        if (loan.Status != "Pending") throw new InvalidOperationException("Only pending loan applications can be decided.");
        loan.Status = approve ? "Approved" : "Rejected"; loan.DecisionBy = actor; loan.DecisionAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await AuditAsync(actor, approve ? "APPROVE" : "REJECT", "Loan", loan.Id.ToString(), $"{loan.LoanNumber} {loan.Status.ToLowerInvariant()}");
    }

    public async Task<BankingTransaction> DisburseLoanAsync(int loanId, string actor)
    {
        await using var scope = await db.Database.BeginTransactionAsync();
        var loan = await db.Loans.FirstOrDefaultAsync(x => x.Id == loanId) ?? throw new InvalidOperationException("Loan was not found.");
        if (loan.Status != "Approved") throw new InvalidOperationException("Only an approved loan can be disbursed.");
        var account = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == loan.DisbursementAccountId) ?? throw new InvalidOperationException("Disbursement account was not found.");
        EnsureAccountCanTransact(account);
        account.Balance += loan.Principal;
        var entry = new BankingTransaction
        {
            Reference = NewReference("TXN"), Type = "Loan Disbursement", ToAccountId = account.Id,
            MemberId = loan.MemberId, Amount = loan.Principal, Description = $"Loan disbursement {loan.LoanNumber}", PostedBy = actor
        };
        loan.Status = "Disbursed"; loan.DisbursedAt = DateTime.UtcNow;
        db.BankingTransactions.Add(entry);
        await db.SaveChangesAsync();
        db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = entry.Id, AccountId = account.Id, Credit = loan.Principal, Debit = 0m, Narration = entry.Description });
        var branchId = await BranchForMemberAsync(loan.MemberId);
        await accounting.PostAsync("Loan Disbursement", entry.Id, entry.Description,
            [new("1100", loan.Principal, 0m, "Loan principal receivable", branchId), new(account.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000", 0m, loan.Principal, "Member deposit liability", branchId)], actor, branchId);
        AddAudit(actor, "DISBURSE", "Loan", loan.Id.ToString(), $"Disbursed {loan.Principal:C} to {account.AccountNumber}");
        await db.SaveChangesAsync(); await scope.CommitAsync();
        return entry;
    }

    public async Task<BankingTransaction> RepayLoanAsync(int loanId, int payingAccountId, decimal amount, string actor)
    {
        ValidateAmount(amount);
        await using var scope = await db.Database.BeginTransactionAsync();
        var loan = await db.Loans.FirstOrDefaultAsync(x => x.Id == loanId) ?? throw new InvalidOperationException("Loan was not found.");
        if (loan.Status != "Disbursed") throw new InvalidOperationException("Only disbursed loans can receive repayments.");
        if (await db.LoanInstallments.AnyAsync(x => x.LoanId == loanId))
            throw new InvalidOperationException("This loan has an EMI schedule. Record repayments through the scheduled installment workflow.");
        var outstanding = loan.Principal - loan.AmountRepaid;
        if (amount > outstanding) throw new InvalidOperationException($"Repayment exceeds outstanding principal of {outstanding:C}.");
        var account = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == payingAccountId) ?? throw new InvalidOperationException("Paying account was not found.");
        if (account.MemberId != loan.MemberId) throw new InvalidOperationException("Repayment must come from an account belonging to the borrower.");
        EnsureAccountCanTransact(account);
        if (account.Balance < amount) throw new InvalidOperationException("Insufficient balance for this repayment.");
        account.Balance -= amount; loan.AmountRepaid += amount;
        if (loan.AmountRepaid >= loan.Principal) { loan.Status = "Completed"; loan.ClosedAt = DateTime.UtcNow; }
        var entry = new BankingTransaction
        {
            Reference = NewReference("TXN"), Type = "Loan Repayment", FromAccountId = account.Id,
            MemberId = loan.MemberId, Amount = amount, Description = $"Loan repayment {loan.LoanNumber}", PostedBy = actor
        };
        db.BankingTransactions.Add(entry); await db.SaveChangesAsync();
        db.LedgerEntries.Add(new LedgerEntry { BankingTransactionId = entry.Id, AccountId = account.Id, Debit = amount, Credit = 0m, Narration = entry.Description });
        var branchId = await BranchForMemberAsync(loan.MemberId);
        await accounting.PostAsync("Loan Repayment", entry.Id, entry.Description,
            [new(account.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000", amount, 0m, "Member deposit liability reduced", branchId), new("1100", 0m, amount, "Loan principal recovered", branchId)], actor, branchId);
        AddAudit(actor, "REPAY", "Loan", loan.Id.ToString(), $"Repayment of {amount:C}; outstanding principal {loan.Principal - loan.AmountRepaid:C}");
        await db.SaveChangesAsync(); await scope.CommitAsync();
        return entry;
    }

    public async Task<StandingInstruction> CreateStandingInstructionAsync(int fromId, int toId, decimal amount, string frequency, DateTime firstRun, string actor)
    {
        ValidateAmount(amount);
        if (fromId == toId) throw new InvalidOperationException("Source and destination accounts must be different.");
        if (frequency is not ("Daily" or "Weekly" or "Monthly")) throw new InvalidOperationException("Choose a valid frequency.");
        var from = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == fromId) ?? throw new InvalidOperationException("Source account was not found.");
        var to = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == toId) ?? throw new InvalidOperationException("Destination account was not found.");
        EnsureAccountCanTransact(from); EnsureAccountCanTransact(to);
        var firstRunUtc = firstRun.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(firstRun, DateTimeKind.Utc) : firstRun.ToUniversalTime();
        if (firstRunUtc < DateTime.UtcNow.Date.AddDays(-1))
            throw new InvalidOperationException("First run date cannot be in the past.");
        var instruction = new StandingInstruction
        {
            Reference = NewReference("SI"), FromAccountId = fromId, ToAccountId = toId,
            Amount = amount, Frequency = frequency, NextRunAt = firstRunUtc, CreatedBy = actor
        };
        db.StandingInstructions.Add(instruction); await db.SaveChangesAsync();
        await AuditAsync(actor, "CREATE", "StandingInstruction", instruction.Id.ToString(), $"Created {frequency.ToLowerInvariant()} transfer {instruction.Reference}");
        return instruction;
    }

    public async Task SetStandingInstructionStatusAsync(int id, bool active, string actor)
    {
        var instruction = await db.StandingInstructions.FindAsync(id) ?? throw new InvalidOperationException("Standing instruction was not found.");
        instruction.IsActive = active;
        await db.SaveChangesAsync();
        await AuditAsync(actor, active ? "ENABLE" : "PAUSE", "StandingInstruction", id.ToString(), $"{instruction.Reference} {(active ? "enabled" : "paused")}");
    }

    public async Task RunStandingInstructionAsync(int id, string actor, bool requireDue = false)
    {
        await using var scope = await db.Database.BeginTransactionAsync();
        var instruction = await db.StandingInstructions.FirstOrDefaultAsync(x => x.Id == id) ?? throw new InvalidOperationException("Standing instruction was not found.");
        var now = DateTime.UtcNow;
        if (!instruction.IsActive) throw new InvalidOperationException("This standing instruction is paused.");
        if (requireDue && instruction.NextRunAt > now) throw new InvalidOperationException("This instruction is not due yet.");
        var from = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == instruction.FromAccountId) ?? throw new InvalidOperationException("Source account was not found.");
        var to = await db.BankAccounts.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == instruction.ToAccountId) ?? throw new InvalidOperationException("Destination account was not found.");
        EnsureAccountCanTransact(from); EnsureAccountCanTransact(to);
        if (from.Balance < instruction.Amount) throw new InvalidOperationException("Standing instruction failed: insufficient source balance. It remains active for the next scheduled run.");
        from.Balance -= instruction.Amount; to.Balance += instruction.Amount;
        var entry = new BankingTransaction
        {
            Reference = NewReference("TXN"), Type = "Standing Transfer", FromAccountId = from.Id, ToAccountId = to.Id,
            MemberId = from.MemberId, Amount = instruction.Amount, Description = $"Standing instruction {instruction.Reference}", PostedBy = actor
        };
        db.BankingTransactions.Add(entry); await db.SaveChangesAsync();
        db.LedgerEntries.AddRange(
            new LedgerEntry { BankingTransactionId = entry.Id, AccountId = from.Id, Debit = instruction.Amount, Narration = entry.Description },
            new LedgerEntry { BankingTransactionId = entry.Id, AccountId = to.Id, Credit = instruction.Amount, Narration = entry.Description });
        var fromCode = from.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
        var toCode = to.AccountType is "Fixed Deposit" or "Recurring Deposit" ? "2010" : "2000";
        var fromBranchId = await BranchForMemberAsync(from.MemberId);
        var toBranchId = await BranchForMemberAsync(to.MemberId);
        await accounting.PostAsync("Standing Transfer", entry.Id, entry.Description,
            [new(fromCode, instruction.Amount, 0m, "Standing transfer from member deposit liability", fromBranchId), new(toCode, 0m, instruction.Amount, "Standing transfer to member deposit liability", toBranchId)], actor);
        instruction.LastRunAt = now; instruction.NextRunAt = NextOccurrence(instruction.NextRunAt, instruction.Frequency, now);
        instruction.LastResult = $"Successful · {entry.Reference}";
        AddAudit(actor, "RUN", "StandingInstruction", instruction.Id.ToString(), $"Executed {instruction.Reference} for {instruction.Amount:C}");
        await db.SaveChangesAsync(); await scope.CommitAsync();
    }

    public async Task<int> ProcessDueStandingInstructionsAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var dueIds = await db.StandingInstructions.AsNoTracking()
            .Where(x => x.IsActive && x.NextRunAt <= now)
            .OrderBy(x => x.NextRunAt)
            .ThenBy(x => x.Id)
            .Select(x => x.Id)
            .Take(50)
            .ToListAsync(cancellationToken);
        var completed = 0;
        foreach (var id in dueIds)
        {
            try { await RunStandingInstructionAsync(id, "Scheduled Processor", true); completed++; }
            catch (InvalidOperationException ex)
            {
                var instruction = await db.StandingInstructions.FindAsync(new object[] { id }, cancellationToken);
                if (instruction is not null)
                {
                    instruction.LastRunAt = DateTime.UtcNow;
                    if (!ex.Message.Contains("insufficient", StringComparison.OrdinalIgnoreCase))
                        instruction.NextRunAt = NextOccurrence(instruction.NextRunAt, instruction.Frequency, DateTime.UtcNow);
                    instruction.LastResult = ex.Message;
                    await db.SaveChangesAsync(cancellationToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                var instruction = await db.StandingInstructions.FindAsync(new object[] { id }, cancellationToken);
                if (instruction is not null)
                {
                    instruction.LastRunAt = DateTime.UtcNow;
                    instruction.LastResult = "Processing error; will retry.";
                    await db.SaveChangesAsync(cancellationToken);
                }
            }
        }
        return completed;
    }

    private async Task AuditAsync(string actor, string action, string entity, string entityId, string details)
    {
        AddAudit(actor, action, entity, entityId, details);
        await db.SaveChangesAsync();
    }

    private void AddAudit(string actor, string action, string entity, string entityId, string details)
        => db.AuditLogs.Add(new AuditLog { Actor = actor, Action = action, Entity = entity, EntityId = entityId, Details = details });

    private static void ValidateAmount(decimal amount)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount) throw new InvalidOperationException("Amount must be greater than zero and have no more than two decimal places.");
    }
    private static void EnsureAccountCanTransact(BankAccount account)
    {
        if (account.Status != "Active") throw new InvalidOperationException($"Account {account.AccountNumber} is {account.Status.ToLowerInvariant()} and cannot be used.");
        if (account.Member?.Status == "Inactive") throw new InvalidOperationException("The account holder is inactive.");
    }
    private Task<int?> BranchForMemberAsync(int memberId) => db.MemberRegistryProfiles.Where(x => x.MemberId == memberId).Select(x => x.BranchId).FirstOrDefaultAsync();

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string NewAccountNumber() => $"61{DateTime.UtcNow:yyMMdd}{RandomNumberGenerator.GetInt32(10000000, 99999999)}";
    private static string NewReference(string prefix) => $"{prefix}-{DateTime.UtcNow:yyMMddHHmmss}-{Guid.NewGuid():N}".Substring(0, prefix.Length + 1 + 12 + 1 + 8);
    private static DateTime NextOccurrence(DateTime from, string frequency, DateTime now)
    {
        var next = from;
        do { next = frequency switch { "Daily" => next.AddDays(1), "Weekly" => next.AddDays(7), _ => next.AddMonths(1) }; } while (next <= now);
        return next;
    }
}
