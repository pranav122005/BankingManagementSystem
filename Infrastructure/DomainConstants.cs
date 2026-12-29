namespace BankingManagementSystem.Infrastructure;

/// <summary>
/// Standardized domain constants eliminating magic strings across services, pages, and tests.
/// </summary>
public static class DomainConstants
{
    public static class ChartCodes
    {
        public const string CashInHand = "1000";
        public const string BankCurrentAccount = "1010";
        public const string LoansReceivable = "1100";
        public const string AccruedInterestReceivable = "1200";
        public const string Investments = "1300";
        public const string MemberSavingsDeposits = "2000";
        public const string TermDeposits = "2010";
        public const string SalaryPayable = "2020";
        public const string InterBranchClearing = "2030";
        public const string StatutoryDeductionsPayable = "2040";
        public const string AgentCommissionPayable = "2050";
        public const string ShareDividendPayable = "2060";
        public const string ShareCapital = "3000";
        public const string OpeningBalanceClearing = "3990";
        public const string LoanInterestIncome = "4000";
        public const string ServiceChargeIncome = "4010";
        public const string OtherOperatingIncome = "4020";
        public const string SalaryExpense = "5000";
        public const string DepositInterestExpense = "5010";
        public const string DividendExpense = "5020";
        public const string AgentCommissionExpense = "5030";
    }

    public static class AccountTypes
    {
        public const string Savings = "Savings";
        public const string Current = "Current";
        public const string RecurringDeposit = "Recurring Deposit";
        public const string FixedDeposit = "Fixed Deposit";

        public static readonly IReadOnlyList<string> All = [Savings, Current, RecurringDeposit, FixedDeposit];
        public static bool IsTermDeposit(string accountType) => accountType is FixedDeposit or RecurringDeposit;
    }

    public static class AccountStatuses
    {
        public const string Active = "Active";
        public const string Frozen = "Frozen";
        public const string Closed = "Closed";
    }

    public static class LoanStatuses
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
        public const string Disbursed = "Disbursed";
        public const string Completed = "Completed";
    }

    public static class LeaveTypes
    {
        public const string Casual = "Casual";
        public const string Sick = "Sick";
        public const string Earned = "Earned";
        public const string Privilege = "Privilege";
        public const string Maternity = "Maternity";
        public const string Unpaid = "Unpaid";

        public static readonly IReadOnlyList<string> All = [Casual, Sick, Earned, Privilege, Maternity, Unpaid];
    }
}
