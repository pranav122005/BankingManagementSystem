# Double-Entry Accounting & Chart of Accounts

## Seeded Chart of Accounts

| Code | Name | Type | Normal Balance |
|---|---|---|---|
| `1000` | Cash in Hand | Asset | Debit |
| `1010` | Bank Current Account | Asset | Debit |
| `1100` | Loans Receivable | Asset | Debit |
| `1200` | Accrued Interest Receivable | Asset | Debit |
| `1300` | Investments | Asset | Debit |
| `2000` | Member Savings Deposits | Liability | Credit |
| `2010` | Fixed / Recurring Deposits | Liability | Credit |
| `2020` | Salary Payable | Liability | Credit |
| `2030` | Inter-Branch Clearing | Liability | Credit |
| `2040` | Statutory Deductions Payable | Liability | Credit |
| `2050` | Agent Commission Payable | Liability | Credit |
| `2060` | Share Dividend Payable | Liability | Credit |
| `3000` | Share Capital | Equity | Credit |
| `3990` | Opening Balance Clearing | Equity | Credit |
| `4000` | Loan Interest Income | Income | Credit |
| `4010` | Service Charge Income | Income | Credit |
| `4020` | Other Operating Income | Income | Credit |
| `5000` | Salary Expense | Expense | Debit |
| `5010` | Deposit Interest Expense | Expense | Debit |
| `5020` | Dividend Expense | Expense | Debit |
| `5030` | Agent Commission Expense | Expense | Debit |

## Standard Journal Mappings

- **Cash Deposit:** Dr `1000` / Cr `2000` (or `2010` for FD/RD)
- **Cash Withdrawal:** Dr `2000` (or `2010`) / Cr `1000`
- **Account & Standing Transfer:** Dr source deposit (`2000`/`2010`) / Cr destination deposit (`2000`/`2010`)
- **Daily Collection (Cash/Device):** Dr `1000` / Cr deposit (`2000`/`2010`)
- **Daily Collection (UPI/Bank Transfer):** Dr `1010` / Cr deposit (`2000`/`2010`)
- **Loan Disbursement:** Dr `1100` / Cr deposit (`2000`/`2010`)
- **Loan EMI Payment:** Dr deposit (`2000`/`2010`) / Cr `1100` (principal) + Cr `4000` (interest)
- **Payroll Accrual (net of unpaid leave):** Dr `5000` / Cr `2040` (statutory) + Cr `2020` (net payable)
- **Agent Commission Payout:** Dr `2050` / Cr `1000` or `1010`
- **Transaction Reversal:** Mirror lines of the original journal matched by `(SourceType, SourceId)`; original marked `Reversed`

## Opening Cash / Bank Reconciliation

Cash/bank outflows are blocked unless `1000` or `1010` has sufficient posted debit balance. Record verified opening funds with a Manager/Admin manual voucher:
- Debit `1000` (Cash in Hand) or `1010` (Bank Current Account)
- Credit `3990` (Opening Balance Clearing)
