using BankingManagementSystem.Data;
using BankingManagementSystem.Models;
using BankingManagementSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace BankingManagementSystem.Pages;

public class SuiteModel(BankingDbContext db, CooperativeOperationsService ops, AccountingService accounting) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Area { get; set; } = "Overview";
    [BindProperty(SupportsGet = true)] public int? AccountId { get; set; }
    [BindProperty(SupportsGet = true)] public int? PayslipId { get; set; }
    [BindProperty(SupportsGet = true)] public string Language { get; set; } = "English";
    public string Actor => User.Identity?.Name ?? "system";
    public List<Member> Members { get; private set; } = [];
    public List<BankAccount> Accounts { get; private set; } = [];
    public List<Branch> Branches { get; private set; } = [];
    public List<InvestmentHolding> Investments { get; private set; } = [];
    public List<Employee> Employees { get; private set; } = [];
    public List<Loan> Loans { get; private set; } = [];
    public List<JournalEntry> Journals { get; private set; } = [];
    public List<JournalLine> JournalLines { get; private set; } = [];
    public List<ChartOfAccount> ChartAccounts { get; private set; } = [];
    public List<ChequeBook> ChequeBooks { get; private set; } = [];
    public List<ChequePayment> ChequePayments { get; private set; } = [];
    public List<ChequeStopPayment> ChequeStops { get; private set; } = [];
    public List<PayrollRun> PayrollRuns { get; private set; } = [];
    public List<Payslip> Payslips { get; private set; } = [];
    public List<EmployeeLeave> Leaves { get; private set; } = [];
    public List<ShareDividend> Dividends { get; private set; } = [];
    public List<ShareClass> ShareClasses { get; private set; } = [];
    public List<ShareCertificate> Certificates { get; private set; } = [];
    public List<ShareTransfer> ShareTransfers { get; private set; } = [];
    public Payslip? SelectedPayslip { get; private set; }
    public Employee? PayslipEmployee { get; private set; }
    public PayrollRun? PayslipRun { get; private set; }
    public List<ShareDividendPayment> DividendPayments { get; private set; } = [];
    public List<ServiceChargeRule> ChargeRules { get; private set; } = [];
    public List<DailyCollection> Collections { get; private set; } = [];
    public List<AgentCommission> Commissions { get; private set; } = [];
    public List<InterBranchTransfer> BranchTransfers { get; private set; } = [];
    public List<ExternalPaymentInstruction> ExternalPayments { get; private set; } = [];
    public List<LoanInstallment> Installments { get; private set; } = [];
    public List<BankCollectionDevice> Devices { get; private set; } = [];
    public List<DepositTerms> DepositProfiles { get; private set; } = [];
    public List<AccountInterestPosting> InterestPostings { get; private set; } = [];
    public List<ReportRun> ReportRuns { get; private set; } = [];
    public List<BackupRecord> Backups { get; private set; } = [];
    public List<MemberRegistryProfile> MemberProfiles { get; private set; } = [];
    public List<BankingTransaction> PassbookTransactions { get; private set; } = [];
    public List<StandingInstruction> StandingInstructions { get; private set; } = [];
    public decimal JournalDebits => JournalLines.Sum(x => x.Debit);
    public decimal JournalCredits => JournalLines.Sum(x => x.Credit);
    public decimal TotalAssets => AccountBalanceByType("Asset");
    public decimal TotalLiabilities => AccountBalanceByType("Liability");
    public decimal TotalIncome => AccountBalanceByType("Income");
    public decimal TotalExpenses => AccountBalanceByType("Expense");

    [BindProperty] public int MemberId { get; set; }
    [BindProperty] public string Profession { get; set; } = "";
    [BindProperty] public string PinCode { get; set; } = "";
    [BindProperty] public string MemberCategory { get; set; } = "Ordinary";
    [BindProperty] public bool VoterEligible { get; set; }
    [BindProperty] public int? MemberBranchId { get; set; }
    [BindProperty] public int DepositAccountId { get; set; }
    [BindProperty] public decimal DepositRate { get; set; }
    [BindProperty] public int DepositTenure { get; set; }
    [BindProperty] public bool DepositAutoRenew { get; set; }
    [BindProperty] public int AccountForInterest { get; set; }
    [BindProperty] public int LoanId { get; set; }
    [BindProperty] public int RepaymentAccountId { get; set; }
    [BindProperty] public long InstallmentId { get; set; }
    [BindProperty] public int ChequeAccountId { get; set; }
    [BindProperty] public int ChequeLeaves { get; set; } = 25;
    [BindProperty] public string FirstChequeNumber { get; set; } = "100001";
    [BindProperty] public string StopChequeNumber { get; set; } = "";
    [BindProperty] public string StopReason { get; set; } = "";
    [BindProperty] public int ChequePayAccountId { get; set; }
    [BindProperty] public string ChequePayNumber { get; set; } = "";
    [BindProperty] public string ChequePayee { get; set; } = "";
    [BindProperty] public decimal ChequePayAmount { get; set; }
    [BindProperty] public string EmployeeName { get; set; } = "";
    [BindProperty] public string EmployeeDesignation { get; set; } = "";
    [BindProperty] public decimal BasicSalary { get; set; }
    [BindProperty] public decimal Hra { get; set; }
    [BindProperty] public decimal OtherAllowance { get; set; }
    [BindProperty] public decimal Pf { get; set; }
    [BindProperty] public decimal ProfessionalTax { get; set; }
    [BindProperty] public int? EmployeeBranchId { get; set; }
    [BindProperty] public int LeaveEmployeeId { get; set; }
    [BindProperty] public string LeaveType { get; set; } = "Casual";
    [BindProperty] public DateTime LeaveFrom { get; set; } = DateTime.Today;
    [BindProperty] public DateTime LeaveTo { get; set; } = DateTime.Today;
    [BindProperty] public string? LeaveReason { get; set; }
    [BindProperty] public string PayrollPeriod { get; set; } = DateTime.Today.ToString("yyyy-MM");
    [BindProperty] public string FinancialYear { get; set; } = "2026-27";
    [BindProperty] public decimal DividendRate { get; set; }
    [BindProperty] public int DividendId { get; set; }
    [BindProperty] public string ShareClassName { get; set; } = "Ordinary";
    [BindProperty] public decimal ShareFaceValue { get; set; } = 10m;
    [BindProperty] public int CertificateMemberId { get; set; }
    [BindProperty] public int CertificateShareClassId { get; set; }
    [BindProperty] public decimal CertificateUnits { get; set; }
    [BindProperty] public int TransferFromMemberId { get; set; }
    [BindProperty] public int TransferToMemberId { get; set; }
    [BindProperty] public decimal TransferUnits { get; set; }
    [BindProperty] public string ChargeName { get; set; } = "Annual maintenance charge";
    [BindProperty] public string ChargeAccountType { get; set; } = "All";
    [BindProperty] public decimal ChargeFixed { get; set; }
    [BindProperty] public decimal ChargeRate { get; set; }
    [BindProperty] public int ChargeRuleId { get; set; }
    [BindProperty] public int CollectionMemberId { get; set; }
    [BindProperty] public int CollectionAccountId { get; set; }
    [BindProperty] public int? AgentEmployeeId { get; set; }
    [BindProperty] public decimal CollectionAmount { get; set; }
    [BindProperty] public string CollectionMode { get; set; } = "Cash";
    [BindProperty] public int CommissionEmployeeId { get; set; }
    [BindProperty] public string CommissionPeriod { get; set; } = DateTime.Today.ToString("yyyy-MM");
    [BindProperty] public decimal CommissionRate { get; set; } = 2;
    [BindProperty] public string BranchCode { get; set; } = "BR-001";
    [BindProperty] public string BranchName { get; set; } = "New Branch";
    [BindProperty] public string BranchAddress { get; set; } = "";
    [BindProperty] public string? BranchIfsc { get; set; }
    [BindProperty] public bool IsHeadOffice { get; set; }
    [BindProperty] public int FromBranchId { get; set; }
    [BindProperty] public int ToBranchId { get; set; }
    [BindProperty] public decimal BranchTransferAmount { get; set; }
    [BindProperty] public int PaymentAccountId { get; set; }
    [BindProperty] public string PaymentRail { get; set; } = "NEFT";
    [BindProperty] public string BeneficiaryName { get; set; } = "";
    [BindProperty] public string BeneficiaryAccount { get; set; } = "";
    [BindProperty] public string BeneficiaryIfsc { get; set; } = "";
    [BindProperty] public decimal PaymentAmount { get; set; }
    [BindProperty] public string DeviceSerial { get; set; } = "";
    [BindProperty] public string DeviceName { get; set; } = "";
    [BindProperty] public int? DeviceBranchId { get; set; }
    [BindProperty] public string DeviceChannel { get; set; } = "Daily Collection";
    [BindProperty] public string VoucherDate { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    [BindProperty] public string VoucherNarration { get; set; } = "";
    [BindProperty] public string DebitCode { get; set; } = "1000";
    [BindProperty] public string CreditCode { get; set; } = "4020";
    [BindProperty] public decimal VoucherAmount { get; set; }
    [BindProperty] public string ReportType { get; set; } = "Trial Balance";
    [BindProperty] public string ReportPeriod { get; set; } = DateTime.Today.ToString("yyyy-MM");
    [BindProperty] public string ReportLanguage { get; set; } = "English";
    [BindProperty] public bool ConfirmRestore { get; set; }
    [BindProperty] public string InvestmentType { get; set; } = "Term Deposit";
    [BindProperty] public string InvestmentInstitution { get; set; } = "";
    [BindProperty] public string InvestmentReference { get; set; } = "";
    [BindProperty] public decimal InvestmentPrincipal { get; set; }
    [BindProperty] public decimal InvestmentRate { get; set; }
    [BindProperty] public DateTime InvestmentStartDate { get; set; } = DateTime.Today;
    [BindProperty] public DateTime? InvestmentMaturityDate { get; set; }
    [BindProperty] public int? InvestmentBranchId { get; set; }
    [BindProperty] public string InvestmentFundingCode { get; set; } = "1010";
    [BindProperty] public int InvestmentId { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        Area = Normalize(Area);
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostSaveMemberProfileAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.SaveMemberProfileAsync(MemberId, Profession, PinCode, MemberCategory, VoterEligible, MemberBranchId); TempData["Success"] = "Member register details saved."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Registry");
    }

    public async Task<IActionResult> OnPostSaveDepositTermsAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.SaveDepositTermsAsync(DepositAccountId, DepositRate, DepositTenure, DepositAutoRenew); TempData["Success"] = "Deposit interest and maturity terms saved."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Deposits");
    }

    public async Task<IActionResult> OnPostProcessMaturitiesAsync()
    {
        if (!CanApprove()) return Forbid();
        try { var interestCount = await ops.AccrueDepositInterestAsync(Actor); var maturityCount = await ops.ProcessDepositMaturitiesAsync(Actor); TempData["Success"] = $"Accrued interest for {interestCount} accounts and processed {maturityCount} maturity record(s)."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Deposits");
    }

    public async Task<IActionResult> OnPostRenewDepositAsync(int accountId)
    {
        if (!CanApprove()) return Forbid();
        try { await ops.RenewMaturedDepositAsync(accountId, Actor); TempData["Success"] = "Matured deposit renewed."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Deposits");
    }

    public async Task<IActionResult> OnPostAccrueInterestAsync()
    {
        if (!CanApprove()) return Forbid();
        try { var count = await ops.AccrueDepositInterestAsync(Actor); TempData["Success"] = $"Interest credited to {count} eligible deposit account(s)."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Deposits");
    }

    public async Task<IActionResult> OnPostGenerateLoanScheduleAsync()
    {
        if (!CanApprove()) return Forbid();
        try { await ops.GenerateLoanScheduleAsync(LoanId); TempData["Success"] = "Reducing-balance installment schedule generated."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Loans");
    }

    public async Task<IActionResult> OnPostPayInstallmentAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.PayLoanInstallmentAsync(InstallmentId, RepaymentAccountId, Actor); TempData["Success"] = "EMI installment posted."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Loans");
    }

    public async Task<IActionResult> OnPostIssueChequeBookAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.IssueChequeBookAsync(ChequeAccountId, ChequeLeaves, FirstChequeNumber); TempData["Success"] = "Cheque book issued."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Cheques");
    }

    public async Task<IActionResult> OnPostProcessChequeAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.ProcessChequePaymentAsync(ChequePayAccountId, ChequePayNumber, ChequePayee, ChequePayAmount, Actor); TempData["Success"] = "Cheque payment posted. The active stop-payment register and duplicate-payment checks were applied."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Cheques");
    }

    public async Task<IActionResult> OnPostStopChequeAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.StopChequeAsync(ChequeAccountId, StopChequeNumber, StopReason, Actor); TempData["Success"] = "Cheque stop-payment instruction recorded."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Cheques");
    }

    public async Task<IActionResult> OnPostAddEmployeeAsync()
    {
        if (!CanApprove()) return Forbid();
        try { await ops.AddEmployeeAsync(EmployeeName, EmployeeDesignation, BasicSalary, Hra, OtherAllowance, Pf, ProfessionalTax, EmployeeBranchId); TempData["Success"] = "Employee record created."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Payroll");
    }

    public async Task<IActionResult> OnPostApplyLeaveAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.ApplyLeaveAsync(LeaveEmployeeId, LeaveType, LeaveFrom, LeaveTo, LeaveReason); TempData["Success"] = "Leave request submitted."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Payroll");
    }

    public async Task<IActionResult> OnPostReviewLeaveAsync(int id, bool approve)
    {
        if (!CanApprove()) return Forbid();
        try { await ops.ReviewLeaveAsync(id, approve); TempData["Success"] = "Leave request reviewed."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Payroll");
    }

    public async Task<IActionResult> OnPostProcessPayrollAsync()
    {
        if (!CanApprove()) return Forbid();
        try { var count = await ops.ProcessPayrollAsync(PayrollPeriod, Actor); TempData["Success"] = $"Payroll processed for {count} employee(s)."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Payroll");
    }

    public async Task<IActionResult> OnPostPayPayslipAsync(int id)
    {
        if (!CanApprove()) return Forbid();
        try { await ops.PayPayslipAsync(id, Actor); TempData["Success"] = "Salary payment posted to cashbook."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Payroll");
    }

    public async Task<IActionResult> OnPostAddShareClassAsync()
    {
        if (!CanApprove()) return Forbid();
        try { await ops.AddShareClassAsync(ShareClassName, ShareFaceValue); TempData["Success"] = "Share class created."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Shares");
    }

    public async Task<IActionResult> OnPostIssueCertificateAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.IssueShareCertificateAsync(CertificateMemberId, CertificateShareClassId, CertificateUnits); TempData["Success"] = "Share certificate issued."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Shares");
    }

    public async Task<IActionResult> OnPostRequestShareTransferAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.RequestShareTransferAsync(TransferFromMemberId, TransferToMemberId, TransferUnits, Actor); TempData["Success"] = "Share transfer submitted for approval."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Shares");
    }

    public async Task<IActionResult> OnPostReviewShareTransferAsync(int id, bool approve)
    {
        if (!CanApprove()) return Forbid();
        try { await ops.ReviewShareTransferAsync(id, approve, Actor); TempData["Success"] = "Share transfer reviewed."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Shares");
    }

    public async Task<IActionResult> OnPostDeclareDividendAsync()
    {
        if (!CanApprove()) return Forbid();
        try { await ops.DeclareDividendAsync(FinancialYear, DividendRate, Actor); TempData["Success"] = "Share dividend declared."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Shares");
    }

    public async Task<IActionResult> OnPostPayDividendAsync()
    {
        if (!CanApprove()) return Forbid();
        try { var count = await ops.PayDividendsAsync(DividendId, Actor); TempData["Success"] = $"Dividend credited to {count} member account(s)."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Shares");
    }

    public async Task<IActionResult> OnPostAddChargeRuleAsync()
    {
        if (!CanApprove()) return Forbid();
        try { await ops.AddServiceChargeRuleAsync(ChargeName, ChargeAccountType, ChargeFixed, ChargeRate); TempData["Success"] = "Service charge rule saved."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Charges");
    }

    public async Task<IActionResult> OnPostApplyChargeAsync()
    {
        if (!CanApprove()) return Forbid();
        try { var count = await ops.ApplyServiceChargeAsync(ChargeRuleId, Actor); TempData["Success"] = $"Charge posted to {count} eligible account(s)."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Charges");
    }

    public async Task<IActionResult> OnPostRecordCollectionAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.RecordDailyCollectionAsync(CollectionMemberId, CollectionAccountId, AgentEmployeeId, CollectionAmount, CollectionMode, Actor); TempData["Success"] = "Daily collection received and posted to the member account."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Collections");
    }

    public async Task<IActionResult> OnPostCalculateCommissionAsync()
    {
        if (!CanApprove()) return Forbid();
        try { await ops.CalculateCommissionAsync(CommissionEmployeeId, CommissionPeriod, CommissionRate, Actor); TempData["Success"] = "Agent commission calculated."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Collections");
    }

    public async Task<IActionResult> OnPostPlaceInvestmentAsync()
    {
        if (!CanApprove()) return Forbid();
        try { await ops.PlaceInvestmentAsync(InvestmentType, InvestmentInstitution, InvestmentReference, InvestmentPrincipal, InvestmentRate, InvestmentStartDate, InvestmentMaturityDate, InvestmentBranchId, InvestmentFundingCode, Actor); TempData["Success"] = "Investment placed and balanced journal posted."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Investments");
    }

    public async Task<IActionResult> OnPostAccrueInvestmentInterestAsync()
    {
        if (!CanApprove()) return Forbid();
        try { var count = await ops.AccrueInvestmentInterestAsync(Actor); TempData["Success"] = $"Investment interest accrued for {count} holding(s)."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Investments");
    }

    public async Task<IActionResult> OnPostRedeemInvestmentAsync(int id)
    {
        if (!CanApprove()) return Forbid();
        try { await ops.RedeemInvestmentAsync(id, Actor); TempData["Success"] = "Investment redeemed; principal and accrued interest were posted to the ledger."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Investments");
    }

    public async Task<IActionResult> OnPostAddBranchAsync()
    {
        if (!User.IsInRole("Admin")) return Forbid();
        try { await ops.AddBranchAsync(BranchCode, BranchName, BranchAddress, BranchIfsc, IsHeadOffice); TempData["Success"] = "Branch created."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Branches");
    }

    public async Task<IActionResult> OnPostBranchTransferAsync()
    {
        if (!CanApprove()) return Forbid();
        try { await ops.TransferBetweenBranchesAsync(FromBranchId, ToBranchId, BranchTransferAmount, Actor); TempData["Success"] = "Inter-branch transfer recorded with a balanced journal."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Branches");
    }

    public async Task<IActionResult> OnPostQueuePaymentAsync()
    {
        if (!CanWrite()) return Forbid();
        try { await ops.QueueExternalPaymentAsync(PaymentAccountId, PaymentRail, BeneficiaryName, BeneficiaryAccount, BeneficiaryIfsc, PaymentAmount, Actor); TempData["Success"] = "Payment instruction queued in sandbox mode. No external bank payment has been sent."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Channels");
    }

    public async Task<IActionResult> OnPostRegisterDeviceAsync()
    {
        if (!CanApprove()) return Forbid();
        try { await ops.RegisterDeviceAsync(DeviceSerial, DeviceName, DeviceBranchId, DeviceChannel); TempData["Success"] = "Collection device registered. Device credentials/protocol still need vendor configuration."; }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Channels");
    }

    public async Task<IActionResult> OnPostManualVoucherAsync()
    {
        if (!CanApprove()) return Forbid();
        try
        {
            await accounting.PostManualAsync(DateTime.Parse(VoucherDate), VoucherNarration, DebitCode, CreditCode, VoucherAmount, Actor);
            TempData["Success"] = "Balanced manual journal voucher posted.";
        }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException or FormatException) { TempData["Error"] = e.Message; }
        return Go("Accounting");
    }

    public async Task<IActionResult> OnPostGenerateReportAsync()
    {
        if (!CanApprove()) return Forbid();
        try
        {
            if (ReportLanguage is not ("English" or "Marathi")) throw new InvalidOperationException("Choose English or Marathi.");
            var allowedReports = new[] { "Daybook", "Cashbook", "General Ledger", "Trial Balance", "Balance Sheet", "Profit and Loss", "Member Register", "Share Register", "Share Certificate Register", "Deposit Register", "Maturity Register", "Loan Outstanding", "Overdue Loans", "Cheque Register", "Standing Instruction Success", "Standing Instruction Failed", "Payroll Register", "Employee Register", "Interest Posting Register", "Daily Collection Register", "Service Charge Register", "Agent Commission Register", "Branch Transfer Register", "Share Dividend Register", "Investment Register", "Profession-wise Member Register", "PIN-wise Member Register", "Voter Member Register", "Account Register", "Branch Trial Balance", "Leave Register", "Loan Comparison", "Form I", "Form J" };
            if (!allowedReports.Contains(ReportType, StringComparer.Ordinal)) throw new InvalidOperationException("Choose a supported report.");
            db.ReportRuns.Add(new ReportRun { ReportType = ReportType, PeriodKey = ReportPeriod, Language = ReportLanguage, GeneratedBy = Actor });
            await db.SaveChangesAsync(); TempData["Success"] = $"{ReportType} report prepared in {ReportLanguage}. Use Print or Export CSV.";
        }
        catch (Exception e) when (e is InvalidOperationException or DbUpdateException) { TempData["Error"] = e.Message; }
        return Go("Reports");
    }

    public async Task<IActionResult> OnPostBackupAsync()
    {
        if (!CanApprove()) return Forbid();
        try
        {
            var root = Path.Combine(AppContext.BaseDirectory, "App_Data", "Backups"); Directory.CreateDirectory(root);
            var file = $"banking-backup-{DateTime.UtcNow:yyyyMMdd-HHmmss}.db"; var target = Path.Combine(root, file);
            await using (var source = new SqliteConnection(db.Database.GetConnectionString()))
            await using (var destination = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = target }.ToString()))
            { await source.OpenAsync(); await destination.OpenAsync(); source.BackupDatabase(destination); }
            var info = new FileInfo(target);
            db.BackupRecords.Add(new BackupRecord { FileName = file, FileSizeBytes = info.Length, CreatedBy = Actor }); await db.SaveChangesAsync();
            TempData["Success"] = $"SQLite backup created: {file}. Keep an off-device copy as well.";
        }
        catch (Exception e) when (e is IOException or SqliteException or InvalidOperationException) { TempData["Error"] = "Backup failed: " + e.Message; }
        return Go("Reports");
    }

    public async Task<IActionResult> OnPostRestoreBackupAsync(string fileName)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        try
        {
            if (!ConfirmRestore) throw new InvalidOperationException("Confirm that you understand the active database will be replaced.");
            var safeName = Path.GetFileName(fileName ?? "");
            if (string.IsNullOrWhiteSpace(safeName) || safeName != fileName || !safeName.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose a valid backup file.");
            var root = Path.Combine(AppContext.BaseDirectory, "App_Data", "Backups");
            var sourcePath = Path.Combine(root, safeName);
            if (!System.IO.File.Exists(sourcePath)) throw new FileNotFoundException("The selected backup file was not found.");
            var connectionString = db.Database.GetConnectionString() ?? throw new InvalidOperationException("Database connection string is unavailable.");
            await using var source = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = sourcePath, Mode = SqliteOpenMode.ReadOnly }.ToString());
            await using var destination = new SqliteConnection(connectionString);
            await source.OpenAsync();
            await destination.OpenAsync();
            source.BackupDatabase(destination);
            await destination.CloseAsync();
            await source.CloseAsync();
            SqliteConnection.ClearAllPools();
            TempData["Success"] = $"Database restored from {safeName}. Sign out and sign in again; verify balances and recent postings.";
        }
        catch (Exception e) when (e is IOException or SqliteException or InvalidOperationException)
        {
            TempData["Error"] = "Restore failed: " + e.Message;
        }
        return Go("Reports");
    }

    public async Task<IActionResult> OnGetExportAsync(string reportType = "Transactions", string language = "English", string? period = null)
    {
        if (!User.IsInRole("Admin") && !User.IsInRole("Manager") && !User.IsInRole("Auditor")) return Forbid();
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        var mr = language == "Marathi";
        string T(string en, string mrText) => mr ? mrText : en;
        var rows = new List<string[]>();
        var today = DateTime.Today;
        DateTime? from = null; DateTime? to = null;
        var selectedPeriod = string.IsNullOrWhiteSpace(period) ? DateTime.Today.ToString("yyyy-MM") : period.Trim();
        if (selectedPeriod.Length is 4 or 7)
        {
            var dateText = selectedPeriod.Length == 7 ? selectedPeriod + "-01" : selectedPeriod + "-01-01";
            if (DateTime.TryParseExact(dateText, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var start))
            { from = start; to = selectedPeriod.Length == 7 ? start.AddMonths(1) : start.AddYears(1); }
        }

        var valid = new[] { "Transactions", "Daybook", "Cashbook", "General Ledger", "Trial Balance", "Balance Sheet", "Profit and Loss", "Member Register", "Share Register", "Share Certificate Register", "Deposit Register", "Maturity Register", "Loan Outstanding", "Overdue Loans", "Cheque Register", "Standing Instruction Success", "Standing Instruction Failed", "Payroll Register", "Employee Register", "Interest Posting Register", "Daily Collection Register", "Service Charge Register", "Agent Commission Register", "Branch Transfer Register", "Share Dividend Register", "Investment Register", "Profession-wise Member Register", "PIN-wise Member Register", "Voter Member Register", "Account Register", "Branch Trial Balance", "Leave Register", "Loan Comparison", "Form I", "Form J" };
        if (!valid.Contains(reportType, StringComparer.Ordinal)) return BadRequest("Unsupported report type.");

        if (reportType is "General Ledger" or "Daybook" or "Cashbook")
        {
            var q = from l in db.JournalLines.AsNoTracking()
                    join a in db.ChartOfAccounts.AsNoTracking() on l.ChartOfAccountId equals a.Id
                    join j in db.JournalEntries.AsNoTracking() on l.JournalEntryId equals j.Id
                    select new { j.Reference, j.PostingDate, a.Code, a.Name, l.Debit, l.Credit, j.Narration, j.BranchId };
            if (from.HasValue) q = q.Where(x => x.PostingDate >= from.Value && x.PostingDate < to!.Value);
            if (reportType == "Cashbook") q = q.Where(x => x.Code == "1000" || x.Code == "1010");
            var gl = await q.OrderBy(x => x.PostingDate).ThenBy(x => x.Reference).ToListAsync();
            rows.Add([T("Reference", "संदर्भ"), T("Date", "दिनांक"), T("Account code", "खाते संकेतांक"), T("Account", "खाते"), T("Branch ID", "शाखा क्रमांक"), T("Debit (INR)", "नावे (रु.)"), T("Credit (INR)", "जमा (रु.)"), T("Narration", "तपशील")]);
            rows.AddRange(gl.Select(x => new[] { x.Reference, x.PostingDate.ToString("yyyy-MM-dd"), x.Code, x.Name, x.BranchId?.ToString() ?? "", x.Debit.ToString("0.00"), x.Credit.ToString("0.00"), x.Narration }));
        }
        else if (reportType is "Trial Balance" or "Balance Sheet" or "Profit and Loss")
        {
            var q = from l in db.JournalLines.AsNoTracking()
                    join a in db.ChartOfAccounts.AsNoTracking() on l.ChartOfAccountId equals a.Id
                    join j in db.JournalEntries.AsNoTracking() on l.JournalEntryId equals j.Id
                    select new { a.Id, a.Code, a.Name, a.AccountType, l.Debit, l.Credit, j.PostingDate };
            if (from.HasValue) q = q.Where(x => x.PostingDate >= from.Value && x.PostingDate < to!.Value);
            var entries = await q.ToListAsync();
            var grouped = entries.GroupBy(x => new { x.Id, x.Code, x.Name, x.AccountType }).Select(g => new { g.Key.Code, g.Key.Name, g.Key.AccountType, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) }).ToList();
            if (reportType == "Balance Sheet") grouped = grouped.Where(x => x.AccountType is "Asset" or "Liability" or "Equity").ToList();
            if (reportType == "Profit and Loss") grouped = grouped.Where(x => x.AccountType is "Income" or "Expense").ToList();
            rows.Add([T("Account code", "खाते संकेतांक"), T("Account", "खाते"), T("Account type", "खात्याचा प्रकार"), T("Debit (INR)", "नावे (रु.)"), T("Credit (INR)", "जमा (रु.)"), T("Normal balance (INR)", "शिल्लक (रु.)")]);
            rows.AddRange(grouped.OrderBy(x => x.Code).Select(x => new[] { x.Code, x.Name, T(x.AccountType, x.AccountType switch { "Asset" => "मालमत्ता", "Liability" => "देयता", "Equity" => "भांडवल", "Income" => "उत्पन्न", "Expense" => "खर्च", _ => x.AccountType }), x.Debit.ToString("0.00"), x.Credit.ToString("0.00"), (x.AccountType is "Asset" or "Expense" ? x.Debit - x.Credit : x.Credit - x.Debit).ToString("0.00") }));
        }
        else if (reportType == "Branch Trial Balance")
        {
            var query = from l in db.JournalLines.AsNoTracking()
                        join a in db.ChartOfAccounts.AsNoTracking() on l.ChartOfAccountId equals a.Id
                        join j in db.JournalEntries.AsNoTracking() on l.JournalEntryId equals j.Id
                        select new { l.BranchId, a.Code, a.Name, l.Debit, l.Credit, j.PostingDate };
            if (from.HasValue) query = query.Where(x => x.PostingDate >= from.Value && x.PostingDate < to!.Value);
            var details = await query.ToListAsync();
            var branches = await db.Branches.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name);
            var grouped = details.GroupBy(x => new { x.BranchId, x.Code, x.Name }).OrderBy(x => x.Key.BranchId).ThenBy(x => x.Key.Code).ToList();
            rows.Add([T("Branch", "शाखा"), T("Account code", "खाते संकेतांक"), T("Account", "खाते"), T("Debit (INR)", "नावे (रु.)"), T("Credit (INR)", "जमा (रु.)"), T("Net debit / (credit)", "निव्वळ नावे / (जमा)")]);
            rows.AddRange(grouped.Select(g => new[] { g.Key.BranchId.HasValue && branches.TryGetValue(g.Key.BranchId.Value, out var name) ? name : "Unassigned / Head Office", g.Key.Code, g.Key.Name, g.Sum(x => x.Debit).ToString("0.00"), g.Sum(x => x.Credit).ToString("0.00"), (g.Sum(x => x.Debit) - g.Sum(x => x.Credit)).ToString("0.00") }));
        }
        else if (reportType is "Member Register" or "Profession-wise Member Register" or "PIN-wise Member Register" or "Voter Member Register")
        {
            var profiles = await db.MemberRegistryProfiles.AsNoTracking().ToListAsync();
            var members = await db.Members.AsNoTracking().OrderBy(x => x.MemberNumber).ToListAsync();
            var combined = members.Select(m => new { Member = m, Profile = profiles.FirstOrDefault(x => x.MemberId == m.Id) }).ToList();
            if (reportType == "Profession-wise Member Register") combined = combined.OrderBy(x => x.Profile?.Profession ?? "").ThenBy(x => x.Member.FullName).ToList();
            if (reportType == "PIN-wise Member Register") combined = combined.OrderBy(x => x.Profile?.PinCode ?? "").ThenBy(x => x.Member.FullName).ToList();
            if (reportType == "Voter Member Register") combined = combined.Where(x => x.Profile?.VoterEligible == true).OrderBy(x => x.Member.MemberNumber).ToList();
            rows.Add([T("Member number", "सभासद क्रमांक"), T("Name", "नाव"), T("Phone", "दूरध्वनी"), T("Email", "ईमेल"), T("Profession", "व्यवसाय"), T("PIN code", "पिन कोड"), T("Category", "वर्ग"), T("Voter eligible", "मतदार पात्र"), T("Status", "स्थिती")]);
            rows.AddRange(combined.Select(x => new[] { x.Member.MemberNumber, x.Member.FullName, x.Member.Phone ?? "", x.Member.Email ?? "", x.Profile?.Profession ?? "", x.Profile?.PinCode ?? "", x.Profile?.MemberCategory ?? "Ordinary", x.Profile?.VoterEligible == true ? "Yes" : "No", x.Member.Status }));
        }
        else if (reportType == "Account Register")
        {
            var accounts = await db.BankAccounts.AsNoTracking().Include(x => x.Member).OrderBy(x => x.AccountNumber).ToListAsync();
            var profiles = await db.MemberRegistryProfiles.AsNoTracking().ToListAsync();
            var branches = await db.Branches.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name);
            rows.Add([T("Account number", "खाते क्रमांक"), T("Member number", "सभासद क्रमांक"), T("Member", "सभासद"), T("Account type", "खात्याचा प्रकार"), T("Opening date", "खाते उघडण्याचा दिनांक"), T("Balance (INR)", "शिल्लक (रु.)"), T("Branch", "शाखा"), T("Status", "स्थिती")]);
            rows.AddRange(accounts.Select(a => { var branchId = profiles.FirstOrDefault(x => x.MemberId == a.MemberId)?.BranchId; return new[] { a.AccountNumber, a.Member?.MemberNumber ?? "", a.Member?.FullName ?? "", a.AccountType, a.OpenedAt.ToString("yyyy-MM-dd"), a.Balance.ToString("0.00"), branchId.HasValue && branches.TryGetValue(branchId.Value, out var name) ? name : "Unassigned", a.Status }; }));
        }
        else if (reportType == "Deposit Register" || reportType == "Maturity Register")
        {
            var accounts = await db.BankAccounts.AsNoTracking().Include(x => x.Member).ToListAsync();
            var terms = await db.DepositTerms.AsNoTracking().ToListAsync();
            rows.Add([T("Account number", "खाते क्रमांक"), T("Member", "सभासद"), T("Type", "प्रकार"), T("Balance (INR)", "शिल्लक (रु.)"), T("Annual rate %", "वार्षिक व्याज %"), T("Maturity date", "मुदतपूर्ती दिनांक"), T("Status", "स्थिती")]);
            var data = accounts.Select(a => new { Account = a, Terms = terms.FirstOrDefault(t => t.AccountId == a.Id) }).Where(x => reportType != "Maturity Register" || x.Terms?.MaturityDate != null).OrderBy(x => x.Terms?.MaturityDate).ToList();
            rows.AddRange(data.Select(x => new[] { x.Account.AccountNumber, x.Account.Member?.FullName ?? "", x.Account.AccountType, x.Account.Balance.ToString("0.00"), x.Terms?.AnnualInterestRate.ToString("0.00") ?? "", x.Terms?.MaturityDate?.ToString("yyyy-MM-dd") ?? "", x.Terms?.Status ?? x.Account.Status }));
        }
        else if (reportType is "Loan Outstanding" or "Overdue Loans")
        {
            var loans = await db.Loans.AsNoTracking().Include(x => x.Member).ToListAsync();
            var installments = await db.LoanInstallments.AsNoTracking().ToListAsync();
            rows.Add([T("Loan number", "कर्ज खाते क्रमांक"), T("Member", "सभासद"), T("Principal", "मूळ रक्कम"), T("Repaid principal", "परतफेड मूळ"), T("Outstanding principal", "बाकी मूळ"), T("Annual interest %", "वार्षिक व्याज %"), T("Overdue installments", "थकीत हप्ते"), T("Days overdue", "थकबाकी दिवस"), T("Asset classification", "मालमत्ता वर्गीकरण"), T("Status", "स्थिती")]);
            var data = loans.Select(l => { var overdueRows = installments.Where(i => i.LoanId == l.Id && i.DueDate.Date < today && i.Status != "Paid").ToList(); var oldest = overdueRows.Count == 0 ? (DateTime?)null : overdueRows.Min(i => i.DueDate.Date); var days = oldest.HasValue ? (today - oldest.Value).Days : 0; return new { Loan = l, Overdue = overdueRows.Count, Days = days, Classification = days > 90 ? "NPA - over 90 days" : days > 0 ? "Overdue / watch" : "Standard / current" }; }).Where(x => reportType != "Overdue Loans" || x.Overdue > 0).ToList();
            rows.AddRange(data.Select(x => new[] { x.Loan.LoanNumber, x.Loan.Member?.FullName ?? "", x.Loan.Principal.ToString("0.00"), x.Loan.AmountRepaid.ToString("0.00"), x.Loan.OutstandingPrincipal.ToString("0.00"), x.Loan.AnnualInterestRate.ToString("0.00"), x.Overdue.ToString(), x.Days.ToString(), x.Classification, x.Loan.Status }));
        }
        else if (reportType == "Cheque Register")
        {
            var books = await db.ChequeBooks.AsNoTracking().ToListAsync(); var stops = await db.ChequeStopPayments.AsNoTracking().ToListAsync(); var payments = await db.ChequePayments.AsNoTracking().ToListAsync();
            rows.Add([T("Book number", "चेक पुस्तक क्रमांक"), T("Account ID", "खाते क्रमांक"), T("Leaves", "पाने"), T("First cheque", "पहिला चेक"), T("Last cheque", "शेवटचा चेक"), T("Book status", "स्थिती"), T("Stopped cheque numbers", "थांबविलेले चेक"), T("Paid cheque numbers", "अदा केलेले चेक")]);
            rows.AddRange(books.Select(b => new[] { b.BookNumber, b.AccountId.ToString(), b.LeafCount.ToString(), b.FirstChequeNumber, b.LastChequeNumber, b.Status, string.Join("; ", stops.Where(s => s.AccountId == b.AccountId).Select(s => s.ChequeNumber)), string.Join("; ", payments.Where(p => p.AccountId == b.AccountId).Select(p => p.ChequeNumber)) }));
        }
        else if (reportType is "Standing Instruction Success" or "Standing Instruction Failed")
        {
            var instructions = await db.StandingInstructions.AsNoTracking().OrderByDescending(x => x.LastRunAt).ToListAsync();
            rows.Add([T("Reference", "संदर्भ"), T("From account", "कडून खाते"), T("To account", "प्रति खाते"), T("Amount", "रक्कम"), T("Frequency", "वारंवारता"), T("Last run", "शेवटची अंमलबजावणी"), T("Last result", "शेवटचा निकाल"), T("Active", "सक्रिय")]);
            var success = reportType == "Standing Instruction Success";
            var filtered = instructions.Where(x => x.LastRunAt.HasValue && success == ((x.LastResult ?? "").Contains("success", StringComparison.OrdinalIgnoreCase) || (x.LastResult ?? "").Contains("executed", StringComparison.OrdinalIgnoreCase))).ToList();
            rows.AddRange(filtered.Select(x => new[] { x.Reference, x.FromAccountId.ToString(), x.ToAccountId.ToString(), x.Amount.ToString("0.00"), x.Frequency, x.LastRunAt?.ToString("yyyy-MM-dd HH:mm") ?? "", x.LastResult ?? "Not run", x.IsActive ? "Yes" : "No" }));
        }
        else if (reportType == "Share Register")
        {
            var shares = await db.ShareTransactions.AsNoTracking().Include(x => x.Member).OrderBy(x => x.CreatedAt).ToListAsync();
            rows.Add([T("Reference", "संदर्भ"), T("Date", "दिनांक"), T("Member number", "सभासद क्रमांक"), T("Member", "सभासद"), T("Transaction", "व्यवहार"), T("Units", "भाग"), T("Unit price", "भाग किंमत"), T("Amount", "रक्कम")]);
            rows.AddRange(shares.Select(x => new[] { x.Reference, x.CreatedAt.ToString("yyyy-MM-dd"), x.Member?.MemberNumber ?? "", x.Member?.FullName ?? "", x.Type, x.Units.ToString("0.####"), x.UnitPrice.ToString("0.00"), x.Amount.ToString("0.00") }));
        }
        else if (reportType == "Share Certificate Register")
        {
            var certificates = await db.ShareCertificates.AsNoTracking().OrderByDescending(x => x.IssuedAt).ToListAsync();
            var members = await db.Members.AsNoTracking().ToListAsync();
            var shareClasses = await db.ShareClasses.AsNoTracking().ToListAsync();
            rows.Add([T("Certificate number", "प्रमाणपत्र क्रमांक"), T("Member number", "सभासद क्रमांक"), T("Member", "सभासद"), T("Share class", "भाग वर्ग"), T("Units", "भाग"), T("Issue date", "जारी दिनांक"), T("Status", "स्थिती")]);
            rows.AddRange(certificates.Select(x => new[] { x.CertificateNumber, members.FirstOrDefault(m => m.Id == x.MemberId)?.MemberNumber ?? "", members.FirstOrDefault(m => m.Id == x.MemberId)?.FullName ?? "", shareClasses.FirstOrDefault(c => c.Id == x.ShareClassId)?.Name ?? "", x.Units.ToString("0.####"), x.IssuedAt.ToString("yyyy-MM-dd"), x.Status }));
        }
        else if (reportType == "Payroll Register")
        {
            var slips = await db.Payslips.AsNoTracking().ToListAsync(); var employees = await db.Employees.AsNoTracking().ToListAsync(); var runs = await db.PayrollRuns.AsNoTracking().ToListAsync();
            rows.Add([T("Pay period", "वेतन कालावधी"), T("Employee code", "कर्मचारी क्रमांक"), T("Employee", "कर्मचारी"), T("Gross", "एकूण वेतन"), T("Deductions", "कपात"), T("Net pay", "निव्वळ वेतन"), T("Status", "स्थिती")]);
            rows.AddRange(slips.Select(x => new[] { runs.FirstOrDefault(r => r.Id == x.PayrollRunId)?.PeriodKey ?? "", employees.FirstOrDefault(e => e.Id == x.EmployeeId)?.EmployeeCode ?? "", employees.FirstOrDefault(e => e.Id == x.EmployeeId)?.FullName ?? "", x.GrossPay.ToString("0.00"), x.Deductions.ToString("0.00"), x.NetPay.ToString("0.00"), x.PaymentStatus }));
        }
        else if (reportType == "Interest Posting Register")
        {
            var postings = await db.AccountInterestPostings.AsNoTracking().OrderByDescending(x => x.PostedAt).ToListAsync();
            rows.Add([T("Account ID", "खाते क्रमांक"), T("Period", "कालावधी"), T("Annual rate %", "वार्षिक व्याज %"), T("Days", "दिवस"), T("Interest amount", "व्याज रक्कम"), T("Posted at", "नोंद दिनांक")]);
            rows.AddRange(postings.Select(x => new[] { x.AccountId.ToString(), x.PeriodKey, x.RatePercent.ToString("0.00"), x.Days.ToString(), x.Amount.ToString("0.00"), x.PostedAt.ToString("yyyy-MM-dd HH:mm") }));
        }
        else if (reportType == "Daily Collection Register")
        {
            var items = await db.DailyCollections.AsNoTracking().OrderByDescending(x => x.CollectedAt).ToListAsync();
            rows.Add([T("Collection reference", "वसुली संदर्भ"), T("Member ID", "सभासद क्रमांक"), T("Account ID", "खाते क्रमांक"), T("Agent ID", "प्रतिनिधी क्रमांक"), T("Amount", "रक्कम"), T("Mode", "पद्धत"), T("Collected at", "वसुली दिनांक")]);
            rows.AddRange(items.Select(x => new[] { x.ReceiptNumber, x.MemberId.ToString(), x.AccountId.ToString(), x.AgentEmployeeId?.ToString() ?? "", x.Amount.ToString("0.00"), x.CollectionMode, x.CollectedAt.ToString("yyyy-MM-dd HH:mm") }));
        }
        else if (reportType == "Service Charge Register")
        {
            var items = await db.ServiceChargePostings.AsNoTracking().OrderByDescending(x => x.PostedAt).ToListAsync();
            rows.Add([T("Reference", "संदर्भ"), T("Rule ID", "नियम क्रमांक"), T("Account ID", "खाते क्रमांक"), T("Amount", "रक्कम"), T("Posted at", "नोंद दिनांक")]);
            rows.AddRange(items.Select(x => new[] { x.Reference, x.ServiceChargeRuleId.ToString(), x.AccountId.ToString(), x.Amount.ToString("0.00"), x.PostedAt.ToString("yyyy-MM-dd HH:mm") }));
        }
        else if (reportType == "Agent Commission Register")
        {
            var items = await db.AgentCommissions.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync();
            rows.Add([T("Employee ID", "कर्मचारी क्रमांक"), T("Period", "कालावधी"), T("Collection total", "एकूण वसुली"), T("Rate %", "दर %"), T("Commission", "कमिशन"), T("Status", "स्थिती")]);
            rows.AddRange(items.Select(x => new[] { x.EmployeeId.ToString(), x.PeriodKey, x.CollectionTotal.ToString("0.00"), x.CommissionRatePercent.ToString("0.00"), x.CommissionAmount.ToString("0.00"), x.Status }));
        }
        else if (reportType == "Branch Transfer Register")
        {
            var items = await db.InterBranchTransfers.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync();
            rows.Add([T("Reference", "संदर्भ"), T("From branch ID", "मूळ शाखा"), T("To branch ID", "गंतव्य शाखा"), T("Amount", "रक्कम"), T("Date", "दिनांक"), T("Status", "स्थिती")]);
            rows.AddRange(items.Select(x => new[] { x.Reference, x.FromBranchId.ToString(), x.ToBranchId.ToString(), x.Amount.ToString("0.00"), x.CreatedAt.ToString("yyyy-MM-dd"), x.Status }));
        }
        else if (reportType == "Share Dividend Register")
        {
            var declarations = await db.ShareDividends.AsNoTracking().OrderByDescending(x => x.DeclaredAt).ToListAsync();
            var payments = await db.ShareDividendPayments.AsNoTracking().ToListAsync();
            rows.Add([T("Financial year", "आर्थिक वर्ष"), T("Rate %", "दर %"), T("Total declared", "घोषित रक्कम"), T("Member entitlements", "सभासद देणी"), T("Paid", "अदा"), T("Status", "स्थिती")]);
            rows.AddRange(declarations.Select(x => new[] { x.FinancialYear, x.DividendRatePercent.ToString("0.00"), x.TotalDeclared.ToString("0.00"), payments.Count(p => p.ShareDividendId == x.Id).ToString(), payments.Count(p => p.ShareDividendId == x.Id && p.Status == "Paid").ToString(), x.Status }));
        }
        else if (reportType == "Leave Register")
        {
            var items = await db.EmployeeLeaves.AsNoTracking().OrderByDescending(x => x.AppliedAt).ToListAsync();
            var employees = await db.Employees.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x);
            rows.Add([T("Employee code", "कर्मचारी क्रमांक"), T("Employee", "कर्मचारी"), T("Leave type", "रजेचा प्रकार"), T("From", "पासून"), T("To", "पर्यंत"), T("Days", "दिवस"), T("Reason", "कारण"), T("Status", "स्थिती")]);
            rows.AddRange(items.Select(x => { employees.TryGetValue(x.EmployeeId, out var e); return new[] { e?.EmployeeCode ?? "", e?.FullName ?? "", x.LeaveType, x.FromDate.ToString("yyyy-MM-dd"), x.ToDate.ToString("yyyy-MM-dd"), x.Days.ToString("0.##"), x.Reason ?? "", x.Status }; }));
        }
        else if (reportType == "Loan Comparison")
        {
            var loans = await db.Loans.AsNoTracking().Include(x => x.Member).OrderBy(x => x.AnnualInterestRate).ToListAsync();
            rows.Add([T("Loan number", "कर्ज क्रमांक"), T("Member", "सभासद"), T("Principal", "मूळ रक्कम"), T("Annual rate %", "वार्षिक व्याज %"), T("Term months", "कालावधी महिने"), T("Monthly EMI (indicative)", "मासिक हप्ता (अंदाजे)"), T("Outstanding principal", "बाकी मूळ"), T("Status", "स्थिती")]);
            rows.AddRange(loans.Select(x => { var r = (decimal)x.AnnualInterestRate / 1200m; var factor = x.TermMonths > 0 ? (decimal)Math.Pow((double)(1 + r), x.TermMonths) : 0m; var emi = x.TermMonths < 1 ? 0m : r == 0 ? x.Principal / x.TermMonths : x.Principal * r * factor / (factor - 1m); return new[] { x.LoanNumber, x.Member?.FullName ?? "", x.Principal.ToString("0.00"), x.AnnualInterestRate.ToString("0.00"), x.TermMonths.ToString(), emi.ToString("0.00"), x.OutstandingPrincipal.ToString("0.00"), x.Status }; }));
        }
        else if (reportType == "Employee Register")
        {
            var items = await db.Employees.AsNoTracking().OrderBy(x => x.EmployeeCode).ToListAsync();
            rows.Add([T("Employee code", "कर्मचारी क्रमांक"), T("Name", "नाव"), T("Designation", "पदनाम"), T("Basic salary", "मूळ वेतन"), T("HRA", "घरभाडे भत्ता"), T("Other allowance", "इतर भत्ते"), T("PF", "भविष्य निर्वाह निधी"), T("Professional tax", "व्यावसायिक कर"), T("Status", "स्थिती")]);
            rows.AddRange(items.Select(x => new[] { x.EmployeeCode, x.FullName, x.Designation, x.BasicSalary.ToString("0.00"), x.HouseRentAllowance.ToString("0.00"), x.OtherAllowance.ToString("0.00"), x.ProvidentFund.ToString("0.00"), x.ProfessionalTax.ToString("0.00"), x.Status }));
        }
        else if (reportType == "Investment Register")
        {
            var items = await db.Investments.AsNoTracking().OrderByDescending(x => x.StartDate).ToListAsync();
            rows.Add([T("Investment number", "गुंतवणूक क्रमांक"), T("Instrument type", "साधन प्रकार"), T("Institution", "संस्था"), T("Instrument reference", "साधन संदर्भ"), T("Principal", "मूळ रक्कम"), T("Annual rate %", "वार्षिक व्याज %"), T("Start date", "प्रारंभ दिनांक"), T("Maturity date", "मुदतपूर्ती दिनांक"), T("Interest accrued", "संचित व्याज"), T("Status", "स्थिती")]);
            rows.AddRange(items.Select(x => new[] { x.InvestmentNumber, x.InstrumentType, x.InstitutionName, x.InstrumentReference, x.PrincipalAmount.ToString("0.00"), x.AnnualInterestRate.ToString("0.00"), x.StartDate.ToString("yyyy-MM-dd"), x.MaturityDate?.ToString("yyyy-MM-dd") ?? "", x.InterestAccrued.ToString("0.00"), x.Status }));
        }
        else if (reportType is "Form I" or "Form J")
        {
            rows.Add([T("Template notice", "नमुना सूचना"), T("Form", "नमुना")]);
            rows.Add([T("This is a data extract template only. It is not an approved statutory return. Obtain the current regulator / department schema and validate before filing.", "हा केवळ माहिती नमुना आहे. हा मंजूर वैधानिक अहवाल नाही. सादरीकरणापूर्वी अद्ययावत नियामक नमुना तपासावा."), reportType]);
        }
        else
        {
            var tx = await db.BankingTransactions.AsNoTracking().Include(x => x.Member).OrderByDescending(x => x.CreatedAt).ToListAsync();
            if (from.HasValue) tx = tx.Where(x => x.CreatedAt >= from.Value && x.CreatedAt < to!.Value).ToList();
            rows.Add([T("Reference", "संदर्भ"), T("Date", "दिनांक"), T("Type", "प्रकार"), T("Member", "सभासद"), T("Amount (INR)", "रक्कम (रु.)"), T("Description", "तपशील"), T("Posted by", "नोंद करणारे")]);
            rows.AddRange(tx.Select(x => new[] { x.Reference, x.CreatedAt.ToString("yyyy-MM-dd HH:mm"), x.Type, x.Member?.FullName ?? x.MemberId?.ToString() ?? "", x.Amount.ToString("0.00"), x.Description, x.PostedBy }));
        }
        var csv = string.Join("\r\n", rows.Select(r => string.Join(",", r.Select(BankingManagementSystem.Infrastructure.CsvSanitizer.Escape))));
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"{reportType.Replace(' ', '-')}-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private async Task LoadAsync()
    {
        Members = await db.Members.AsNoTracking().OrderBy(x => x.FullName).ToListAsync();
        Accounts = await db.BankAccounts.AsNoTracking().Include(x => x.Member).OrderBy(x => x.AccountNumber).ToListAsync();
        Branches = await db.Branches.AsNoTracking().OrderBy(x => x.Code).ToListAsync();
        Investments = await db.Investments.AsNoTracking().OrderByDescending(x => x.StartDate).ToListAsync();
        Employees = await db.Employees.AsNoTracking().OrderBy(x => x.EmployeeCode).ToListAsync();
        Loans = await db.Loans.AsNoTracking().Include(x => x.Member).OrderByDescending(x => x.AppliedAt).ToListAsync();
        ChartAccounts = await db.ChartOfAccounts.AsNoTracking().OrderBy(x => x.Code).ToListAsync();
        Journals = await db.JournalEntries.AsNoTracking().OrderByDescending(x => x.PostingDate).ThenByDescending(x => x.Id).Take(100).ToListAsync();
        JournalLines = await db.JournalLines.AsNoTracking().ToListAsync();
        ChequeBooks = await db.ChequeBooks.AsNoTracking().ToListAsync(); ChequeStops = await db.ChequeStopPayments.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync();
        ChequePayments = await db.ChequePayments.AsNoTracking().OrderByDescending(x => x.PresentedAt).Take(200).ToListAsync();
        PayrollRuns = await db.PayrollRuns.AsNoTracking().OrderByDescending(x => x.ProcessedAt).ToListAsync();
        Payslips = await db.Payslips.AsNoTracking().OrderByDescending(x => x.Id).Take(200).ToListAsync();
        Leaves = await db.EmployeeLeaves.AsNoTracking().OrderByDescending(x => x.AppliedAt).ToListAsync();
        Dividends = await db.ShareDividends.AsNoTracking().OrderByDescending(x => x.DeclaredAt).ToListAsync();
        ShareClasses = await db.ShareClasses.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        Certificates = await db.ShareCertificates.AsNoTracking().OrderByDescending(x => x.IssuedAt).ToListAsync();
        ShareTransfers = await db.ShareTransfers.AsNoTracking().OrderByDescending(x => x.RequestedAt).ToListAsync();
        DividendPayments = await db.ShareDividendPayments.AsNoTracking().ToListAsync();
        ChargeRules = await db.ServiceChargeRules.AsNoTracking().ToListAsync();
        Collections = await db.DailyCollections.AsNoTracking().OrderByDescending(x => x.CollectedAt).Take(200).ToListAsync();
        Commissions = await db.AgentCommissions.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync();
        BranchTransfers = await db.InterBranchTransfers.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync();
        ExternalPayments = await db.ExternalPaymentInstructions.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync();
        Installments = await db.LoanInstallments.AsNoTracking().OrderBy(x => x.DueDate).ThenBy(x => x.InstallmentNumber).Take(200).ToListAsync();
        Devices = await db.BankCollectionDevices.AsNoTracking().ToListAsync();
        DepositProfiles = await db.DepositTerms.AsNoTracking().ToListAsync(); InterestPostings = await db.AccountInterestPostings.AsNoTracking().OrderByDescending(x => x.PostedAt).Take(100).ToListAsync();
        ReportRuns = await db.ReportRuns.AsNoTracking().OrderByDescending(x => x.GeneratedAt).Take(100).ToListAsync();
        Backups = await db.BackupRecords.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(30).ToListAsync();
        MemberProfiles = await db.MemberRegistryProfiles.AsNoTracking().ToListAsync();
        StandingInstructions = await db.StandingInstructions.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync();
        if (PayslipId.HasValue)
        {
            SelectedPayslip = await db.Payslips.AsNoTracking().FirstOrDefaultAsync(x => x.Id == PayslipId.Value);
            if (SelectedPayslip is not null)
            {
                PayslipEmployee = await db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.Id == SelectedPayslip.EmployeeId);
                PayslipRun = await db.PayrollRuns.AsNoTracking().FirstOrDefaultAsync(x => x.Id == SelectedPayslip.PayrollRunId);
            }
        }
        if (AccountId.HasValue)
            PassbookTransactions = await db.BankingTransactions.AsNoTracking().Where(x => x.FromAccountId == AccountId || x.ToAccountId == AccountId).OrderBy(x => x.CreatedAt).ToListAsync();
    }

    private decimal AccountBalanceByType(string type)
    {
        var balances = (from l in JournalLines join a in ChartAccounts on l.ChartOfAccountId equals a.Id where a.AccountType == type group l by a.Id into g select g.Sum(x => x.Debit - x.Credit)).ToList();
        // Asset/expense balances are debit-normal; liabilities/equity/income are credit-normal.
        return type is "Asset" or "Expense" ? balances.Sum() : -balances.Sum();
    }
    private bool CanWrite() => User.IsInRole("Teller") || User.IsInRole("Manager") || User.IsInRole("Admin");
    private bool CanApprove() => User.IsInRole("Manager") || User.IsInRole("Admin");
    private RedirectToPageResult Go(string area) => RedirectToPage("/Suite", new { area, accountId = AccountId, language = Language });
    private static string Normalize(string? area) => area?.Trim() switch
    {
        "Registry" or "Deposits" or "Loans" or "Cheques" or "Payroll" or "Shares" or "Charges" or "Collections" or "Branches" or "Investments" or "Channels" or "Accounting" or "Reports" or "Passbook" or "Payslip" or "Training" => area.Trim(),
        _ => "Overview"
    };
    private static string Csv(string value)
    {
        var first = value.TrimStart(); if (first.Length > 0 && first[0] is '=' or '+' or '-' or '@' or '\t' or '\r') value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
