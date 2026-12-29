using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace BankingManagementSystem.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)] public string FullName { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
}

public class Member
{
    public int Id { get; set; }
    [MaxLength(24)] public string MemberNumber { get; set; } = "";
    [Required, MaxLength(120)] public string FullName { get; set; } = "";
    [MaxLength(20)] public string? Phone { get; set; }
    [MaxLength(160)] public string? Email { get; set; }
    [MaxLength(250)] public string? Address { get; set; }
    [MaxLength(30)] public string? IdentityNumber { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(20)] public string Status { get; set; } = "Active";
    public ICollection<BankAccount> Accounts { get; set; } = new List<BankAccount>();
}

public class BankAccount
{
    public int Id { get; set; }
    [MaxLength(24)] public string AccountNumber { get; set; } = "";
    public int MemberId { get; set; }
    public Member? Member { get; set; }
    [MaxLength(30)] public string AccountType { get; set; } = "Savings";
    public decimal Balance { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Active";
    public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
}

public class BankingTransaction
{
    public long Id { get; set; }
    [MaxLength(32)] public string Reference { get; set; } = "";
    [MaxLength(30)] public string Type { get; set; } = "Deposit";
    public int? FromAccountId { get; set; }
    public BankAccount? FromAccount { get; set; }
    public int? ToAccountId { get; set; }
    public BankAccount? ToAccount { get; set; }
    public int? MemberId { get; set; }
    public Member? Member { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(300)] public string Description { get; set; } = "";
    [MaxLength(30)] public string Status { get; set; } = "Posted";
    public bool IsReversed { get; set; }
    public long? ReversalOfId { get; set; }
    public BankingTransaction? ReversalOf { get; set; }
    [MaxLength(120)] public string PostedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class LedgerEntry
{
    public long Id { get; set; }
    public long BankingTransactionId { get; set; }
    public BankingTransaction? BankingTransaction { get; set; }
    public int AccountId { get; set; }
    public BankAccount? Account { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    [MaxLength(250)] public string Narration { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ShareTransaction
{
    public long Id { get; set; }
    public int MemberId { get; set; }
    public Member? Member { get; set; }
    [MaxLength(20)] public string Type { get; set; } = "Purchase";
    public decimal Units { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(32)] public string Reference { get; set; } = "";
    [MaxLength(120)] public string RecordedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Loan
{
    public int Id { get; set; }
    [MaxLength(24)] public string LoanNumber { get; set; } = "";
    public int MemberId { get; set; }
    public Member? Member { get; set; }
    public int DisbursementAccountId { get; set; }
    public BankAccount? DisbursementAccount { get; set; }
    public decimal Principal { get; set; }
    public decimal AmountRepaid { get; set; }
    public double AnnualInterestRate { get; set; }
    public int TermMonths { get; set; }
    [MaxLength(24)] public string Status { get; set; } = "Pending";
    [MaxLength(300)] public string Purpose { get; set; } = "";
    [MaxLength(120)] public string? DecisionBy { get; set; }
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecisionAt { get; set; }
    public DateTime? DisbursedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    [NotMapped] public decimal OutstandingPrincipal => Math.Max(0, Principal - AmountRepaid);
}

public class StandingInstruction
{
    public int Id { get; set; }
    [MaxLength(32)] public string Reference { get; set; } = "";
    public int FromAccountId { get; set; }
    public BankAccount? FromAccount { get; set; }
    public int ToAccountId { get; set; }
    public BankAccount? ToAccount { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(20)] public string Frequency { get; set; } = "Monthly";
    public DateTime NextRunAt { get; set; }
    public DateTime? LastRunAt { get; set; }
    public bool IsActive { get; set; } = true;
    [MaxLength(250)] public string? LastResult { get; set; }
    [MaxLength(120)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public long Id { get; set; }
    [MaxLength(120)] public string Actor { get; set; } = "";
    [MaxLength(80)] public string Action { get; set; } = "";
    [MaxLength(80)] public string Entity { get; set; } = "";
    [MaxLength(60)] public string EntityId { get; set; } = "";
    [MaxLength(500)] public string Details { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
