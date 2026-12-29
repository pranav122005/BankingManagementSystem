using System.ComponentModel.DataAnnotations;

namespace BankingManagementSystem.Models;

// Extended cooperative-bank operations. Currency properties are converted to paise by BankingDbContext.
public class Branch
{
    public int Id { get; set; }
    [MaxLength(16)] public string Code { get; set; } = "";
    [MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(300)] public string Address { get; set; } = "";
    [MaxLength(20)] public string? Phone { get; set; }
    [MaxLength(20)] public string? IfscCode { get; set; }
    public bool IsHeadOffice { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Active";
}

public class MemberRegistryProfile
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    [MaxLength(100)] public string? Profession { get; set; }
    [MaxLength(12)] public string? PinCode { get; set; }
    [MaxLength(40)] public string MemberCategory { get; set; } = "Ordinary";
    public bool VoterEligible { get; set; }
    public int? BranchId { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class DepositTerms
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public int TenureMonths { get; set; }
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? MaturityDate { get; set; }
    public DateTime LastInterestDate { get; set; } = DateTime.UtcNow.Date;
    public bool AutoRenew { get; set; }
    [MaxLength(24)] public string Compounding { get; set; } = "Monthly";
    [MaxLength(24)] public string Status { get; set; } = "Active";
}

public class ChartOfAccount
{
    public int Id { get; set; }
    [MaxLength(12)] public string Code { get; set; } = "";
    [MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(20)] public string AccountType { get; set; } = "Asset";
    public bool IsSystemAccount { get; set; }
    public bool AllowPosting { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public class JournalEntry
{
    public long Id { get; set; }
    [MaxLength(40)] public string Reference { get; set; } = "";
    [MaxLength(40)] public string SourceType { get; set; } = "Manual";
    public long? SourceId { get; set; }
    public DateTime PostingDate { get; set; } = DateTime.UtcNow.Date;
    [MaxLength(300)] public string Narration { get; set; } = "";
    public int? BranchId { get; set; }
    [MaxLength(120)] public string PostedBy { get; set; } = "";
    [MaxLength(20)] public string Status { get; set; } = "Posted";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class JournalLine
{
    public long Id { get; set; }
    public long JournalEntryId { get; set; }
    public int ChartOfAccountId { get; set; }
    public int? BranchId { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    [MaxLength(250)] public string Narration { get; set; } = "";
}

public class ChequeBook
{
    public int Id { get; set; }
    [MaxLength(32)] public string BookNumber { get; set; } = "";
    public int AccountId { get; set; }
    public int LeafCount { get; set; }
    [MaxLength(24)] public string FirstChequeNumber { get; set; } = "";
    [MaxLength(24)] public string LastChequeNumber { get; set; } = "";
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(24)] public string Status { get; set; } = "Issued";
}

public class ChequeStopPayment
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    [MaxLength(24)] public string ChequeNumber { get; set; } = "";
    [MaxLength(250)] public string Reason { get; set; } = "";
    [MaxLength(24)] public string Status { get; set; } = "Active";
    [MaxLength(120)] public string RequestedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Employee
{
    public int Id { get; set; }
    [MaxLength(24)] public string EmployeeCode { get; set; } = "";
    [MaxLength(120)] public string FullName { get; set; } = "";
    [MaxLength(80)] public string Designation { get; set; } = "";
    [MaxLength(20)] public string? Phone { get; set; }
    [MaxLength(120)] public string? Email { get; set; }
    public DateTime JoiningDate { get; set; } = DateTime.UtcNow.Date;
    public decimal BasicSalary { get; set; }
    public decimal HouseRentAllowance { get; set; }
    public decimal OtherAllowance { get; set; }
    public decimal ProvidentFund { get; set; }
    public decimal ProfessionalTax { get; set; }
    public int? BranchId { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Active";
}

public class PayrollRun
{
    public int Id { get; set; }
    [MaxLength(12)] public string PeriodKey { get; set; } = "";
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(120)] public string ProcessedBy { get; set; } = "";
    public decimal GrossTotal { get; set; }
    public decimal DeductionTotal { get; set; }
    public decimal NetTotal { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Processed";
}

public class Payslip
{
    public int Id { get; set; }
    public int PayrollRunId { get; set; }
    public int EmployeeId { get; set; }
    public decimal GrossPay { get; set; }
    public decimal Deductions { get; set; }
    public decimal NetPay { get; set; }
    [MaxLength(20)] public string PaymentStatus { get; set; } = "Unpaid";
}

public class EmployeeLeave
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    [MaxLength(30)] public string LeaveType { get; set; } = "Casual";
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public decimal Days { get; set; }
    [MaxLength(250)] public string? Reason { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Pending";
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
}

public class ShareClass
{
    public int Id { get; set; }
    [MaxLength(80)] public string Name { get; set; } = "Ordinary";
    public decimal FaceValue { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ShareDividend
{
    public int Id { get; set; }
    [MaxLength(12)] public string FinancialYear { get; set; } = "";
    public decimal DividendRatePercent { get; set; }
    public decimal TotalDeclared { get; set; }
    public DateTime DeclaredAt { get; set; } = DateTime.UtcNow;
    [MaxLength(20)] public string Status { get; set; } = "Declared";
}

public class ShareDividendPayment
{
    public int Id { get; set; }
    public int ShareDividendId { get; set; }
    public int MemberId { get; set; }
    public decimal EligibleUnits { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Pending";
}

public class ServiceChargeRule
{
    public int Id { get; set; }
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(32)] public string AppliesToAccountType { get; set; } = "All";
    public decimal FixedAmount { get; set; }
    public decimal PercentageRate { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ServiceChargePosting
{
    public long Id { get; set; }
    public int ServiceChargeRuleId { get; set; }
    public int AccountId { get; set; }
    [MaxLength(40)] public string Reference { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTime PostedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(20)] public string Status { get; set; } = "Posted";
}

public class DailyCollection
{
    public long Id { get; set; }
    public int MemberId { get; set; }
    public int AccountId { get; set; }
    public int? AgentEmployeeId { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(24)] public string CollectionMode { get; set; } = "Cash";
    [MaxLength(40)] public string ReceiptNumber { get; set; } = "";
    public DateTime CollectedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(20)] public string Status { get; set; } = "Collected";
}

public class AgentCommission
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    [MaxLength(12)] public string PeriodKey { get; set; } = "";
    public decimal CollectionTotal { get; set; }
    public decimal CommissionRatePercent { get; set; }
    public decimal CommissionAmount { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Calculated";
}

public class InterBranchTransfer
{
    public long Id { get; set; }
    public int FromBranchId { get; set; }
    public int ToBranchId { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(40)] public string Reference { get; set; } = "";
    [MaxLength(20)] public string Status { get; set; } = "Posted";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(120)] public string CreatedBy { get; set; } = "";
}

public class ExternalPaymentInstruction
{
    public long Id { get; set; }
    [MaxLength(12)] public string Rail { get; set; } = "NEFT";
    public int FromAccountId { get; set; }
    [MaxLength(120)] public string BeneficiaryName { get; set; } = "";
    [MaxLength(32)] public string BeneficiaryAccount { get; set; } = "";
    [MaxLength(16)] public string IfscCode { get; set; } = "";
    public decimal Amount { get; set; }
    [MaxLength(40)] public string Reference { get; set; } = "";
    [MaxLength(24)] public string Status { get; set; } = "Queued - Sandbox";
    [MaxLength(300)] public string ResponseMessage { get; set; } = "Sandbox queue only; no live bank rail is configured.";
    [MaxLength(120)] public string RequestedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AccountInterestPosting
{
    public long Id { get; set; }
    public int AccountId { get; set; }
    [MaxLength(12)] public string PeriodKey { get; set; } = "";
    public decimal RatePercent { get; set; }
    public int Days { get; set; }
    public decimal Amount { get; set; }
    public DateTime PostedAt { get; set; } = DateTime.UtcNow;
}

public class LoanInstallment
{
    public long Id { get; set; }
    public int LoanId { get; set; }
    public int InstallmentNumber { get; set; }
    public DateTime DueDate { get; set; }
    public decimal EmiAmount { get; set; }
    public decimal PrincipalDue { get; set; }
    public decimal InterestDue { get; set; }
    public decimal PrincipalPaid { get; set; }
    public decimal InterestPaid { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Due";
    public DateTime? PaidAt { get; set; }
}

public class BankCollectionDevice
{
    public int Id { get; set; }
    [MaxLength(60)] public string DeviceSerial { get; set; } = "";
    [MaxLength(100)] public string DeviceName { get; set; } = "";
    public int? BranchId { get; set; }
    [MaxLength(24)] public string Channel { get; set; } = "Daily Collection";
    [MaxLength(24)] public string Status { get; set; } = "Registered";
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}

public class ReportRun
{
    public long Id { get; set; }
    [MaxLength(40)] public string ReportType { get; set; } = "Daybook";
    [MaxLength(12)] public string PeriodKey { get; set; } = "";
    [MaxLength(12)] public string Language { get; set; } = "English";
    [MaxLength(120)] public string GeneratedBy { get; set; } = "";
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(30)] public string Status { get; set; } = "Generated";
}

public class BackupRecord
{
    public long Id { get; set; }
    [MaxLength(180)] public string FileName { get; set; } = "";
    public long FileSizeBytes { get; set; }
    [MaxLength(120)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ShareCertificate
{
    public int Id { get; set; }
    [MaxLength(40)] public string CertificateNumber { get; set; } = "";
    public int MemberId { get; set; }
    public int ShareClassId { get; set; }
    public decimal Units { get; set; }
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(20)] public string Status { get; set; } = "Issued";
}

public class ShareTransfer
{
    public int Id { get; set; }
    public int FromMemberId { get; set; }
    public int ToMemberId { get; set; }
    public decimal Units { get; set; }
    [MaxLength(24)] public string Status { get; set; } = "Pending";
    [MaxLength(120)] public string RequestedBy { get; set; } = "";
    [MaxLength(120)] public string? ReviewedBy { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
}

public class ChequePayment
{
    public long Id { get; set; }
    public int AccountId { get; set; }
    [MaxLength(24)] public string ChequeNumber { get; set; } = "";
    [MaxLength(120)] public string PayeeName { get; set; } = "";
    public decimal Amount { get; set; }
    [MaxLength(40)] public string Reference { get; set; } = "";
    [MaxLength(24)] public string Status { get; set; } = "Paid";
    [MaxLength(120)] public string ProcessedBy { get; set; } = "";
    public DateTime PresentedAt { get; set; } = DateTime.UtcNow;
}

public class InvestmentHolding
{
    public int Id { get; set; }
    [MaxLength(32)] public string InvestmentNumber { get; set; } = "";
    [MaxLength(40)] public string InstrumentType { get; set; } = "Term Deposit";
    [MaxLength(160)] public string InstitutionName { get; set; } = "";
    [MaxLength(60)] public string InstrumentReference { get; set; } = "";
    public decimal PrincipalAmount { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? MaturityDate { get; set; }
    public DateTime LastInterestDate { get; set; } = DateTime.UtcNow.Date;
    public decimal InterestAccrued { get; set; }
    [MaxLength(4)] public string FundingAccountCode { get; set; } = "1010";
    public int? BranchId { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
