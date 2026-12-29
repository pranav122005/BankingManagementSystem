# Banking Management System

A cooperative-bank operations prototype built with **ASP.NET Core Razor Pages, Entity Framework Core and SQLite**. The interface uses a white and purple dashboard theme. It includes staff login, role-based permissions, member/account records, transactional workflows, double-entry journal posting, payroll, shares, deposits, loans, cheque operations, branch registers and report exports.

> **Use limitation:** This is a development and demonstration system, not certified core-banking software. Do not use it to hold customer funds, submit regulatory returns or store real identity documents until it has been independently reviewed, security-hardened, reconciled against an approved chart of accounts and accepted by the bank's compliance, audit and operations teams. Payment-network, ATM, hardware and statutory integrations are represented by adapters, registers or templates; they are not live connections.

## Requirements

- .NET 10 SDK (the SDK, not only a runtime)
- Windows, macOS or Linux
- Internet for the first NuGet restore and external font/icon CDN assets
- SQLite is bundled through the application package; no SQL Server installation is required

## Run on Windows PowerShell

Open PowerShell in the folder containing `BankingManagementSystem.csproj`:

```powershell
dotnet --info
dotnet restore
dotnet build
dotnet run --urls http://localhost:5000
```

Open `http://localhost:5000` in your browser. The first run creates `banking-management.db` and the initial chart of accounts/Head Office branch. The database path can be changed using `ConnectionStrings:BankingDatabase` in `appsettings.json`.

## Initial demonstration accounts

| Role | Email | Initial password |
|---|---|---|
| Administrator | `admin@local.bank` | `Admin@12345` |
| Teller | `teller@local.bank` | `Teller@12345` |

These are demonstration credentials. Sign in as the administrator and change/replace them before exposing the application to another device. The administrator can create Manager, Teller, Auditor and Administrator staff accounts. Passwords require at least 10 characters, uppercase, lowercase, a digit and a symbol. Accounts can be disabled; disabled users are rejected when their session is validated.

## Implemented functional areas

### Member and account operations

- Member registration and contact/status management
- Additional member registry profile: profession, PIN/postal code, member category, voter eligibility and branch assignment
- Member register exports, including profession-wise, PIN-wise and voter-eligible views
- Savings, Current, Recurring Deposit and Fixed Deposit account records
- Deposit, withdrawal, transfer and eligible transaction reversal workflows
- Account status checks and overdraft prevention
- Passbook-style account statement printing from recorded transactions

### Deposits and lending

- Deposit rate/tenure/maturity terms, simple daily pro-rata interest accrual and manager-triggered maturity/renewal processing
- Loan applications, approval/rejection, disbursement and basic principal repayment
- Reducing-balance EMI schedule generation and installment payment with interest/principal split
- Installment sequence/due-date checks, overdue schedules and an over-90-day watch/NPA-style report classification
- Outstanding, overdue and comparative loan reports

### Shares and cooperative administration

- Share classes, member share purchases/redemptions, reviewed share transfers, a certificate register, dedicated CSV export and printable share certificates
- Dividend eligibility calculation, declaration, payable creation and payment to member savings accounts
- Branch register, member-to-branch assignment and inter-branch clearing entries
- Investment holding register, principal placement, simple interest accrual and redemption journal entries

### Accounting and controls

- Seeded chart of accounts
- Journal headers and debit/credit line items
- Strict balanced-journal validation before a journal is posted
- Generated accounting entries for the supported deposit, withdrawal, transfer, loan, share, interest, dividend, payroll, service-charge, collection, investment and cheque workflows
- General ledger, daybook, cashbook, trial balance, balance sheet classification and profit/loss classification exports
- Branch trial balance export
- Manager/admin manual journal vouchers
- Audit log and manager/admin reversal workflow for eligible customer-account transactions
- SQLite backup and administrator-confirmed restore

### Cheques, staff and collections

- Cheque book issue with overlapping-range protection
- Stop-payment instructions checked when a cheque is presented
- Cheque payment workflow verifies issued range, stop status, duplicate payment and available balance
- Employee register, leave request/review, monthly payroll, payslip print and salary payment
- Service charge rules and posting registers
- Daily member collection records, receipt references and agent commission calculations

### Standing instructions, reports and channels

- Daily, weekly and monthly standing instructions with a hosted worker that checks due instructions while the app is running
- Success/failure registers for attempted standing instructions
- CSV exports for the member, account, share, deposit, maturity, loan, cheque, payroll, employee, leave, interest, collection, service charge, commission, branch transfer, dividend and investment registers
- English and Marathi report column headings for selected exported registers
- Form I/Form J placeholder exports with a warning that current official schemas must be obtained and validated
- Sandbox queue records for NEFT/RTGS/IMPS/ATM/internet-banking payment requests
- Collection-device registry for future machine/provider integrations
- Internal staff-training notes in the application

## Roles and access

- **Teller:** day-to-day member/account operations and supported transactions
- **Manager:** teller permissions plus approvals, deposit/loan operations, vouchers, reversal, reports and branch operations
- **Administrator:** manager permissions plus staff account administration and database restore
- **Auditor:** read-only access to available screens and registers

Server-side role checks are used for write handlers. Hiding a button is not the security control.

## Important calculation and accounting assumptions

- Money and share decimals are stored as integer minor units (paise/hundredths) in SQLite using an EF Core value converter.
- The general ledger is the accounting source for the reports. It uses the seeded chart of accounts, journal lines and balanced debit/credit rules.
- Cash and bank payments are checked against the posted control-account balance. Before paying a cheque, payroll, redeeming shares or placing an investment, enter and reconcile the institution's verified opening funds using a manager/admin manual voucher: debit `1000` (Cash in Hand) or `1010` (Bank Current Account), and credit `3990` (Opening Balance Clearing). Never use an invented balance; the voucher must match the actual cash/bank reconciliation.
- Deposit interest is simple pro-rata daily interest based on the account balance and the days since the previous interest posting. It is not a configurable bank-grade tier/compound/TDS engine.
- Loan EMI uses a reducing-balance formula and a generated schedule. The schedule is generated once and then installment rows are paid in order; there is no penalty, moratorium, restructuring or statutory NPA engine.
- Payroll currently calculates fixed salary components less configured PF/professional-tax deductions. It is not a complete attendance, tax, gratuity, loan deduction or statutory payroll product.
- The >90-day loan classification is a generic report indicator only. It must not be treated as an official regulatory classification without jurisdictional validation.
- Branch attribution depends on the member/employee/device/holding branch records. Records without a branch are reported as unassigned/head-office context.

## Integrations that still require external setup

The following brochure items need agreements, vendor APIs, hardware protocols, credentials, certification or official statutory templates that are not available in this project. The app has only local records, queues or training placeholders for them:

- Live NEFT, RTGS, IMPS, ATM, internet banking, telebanking, biometric and payment-gateway connections
- Daily savings collection machine / micro-ATM / passbook printer hardware communication
- Interbank settlement, clearing-house files, real external account validation and live beneficiary verification
- Official Form I, Form J, RBI/cooperative-department statutory return schemas and filing
- Production KYC/AML, identity-document storage, Aadhaar/PAN verification, sanctions screening and regulatory reporting
- Production-grade maker-checker approval for every posting type, 2FA/OTP, tamper-evident audit storage and full backup disaster recovery

## Database and upgrade notes

- Default database file: `banking-management.db` in the application working directory.
- Backups created in the UI are written under `App_Data/Backups` relative to the application's runtime base directory.
- The startup initializer uses `EnsureCreated` plus additive SQLite DDL for the extended tables so the prior starter database can retain its original members/accounts/transactions. Before future production schema changes, use reviewed EF Core migrations and a verified backup/restore procedure.
- To move an existing local installation, stop the app and copy its `banking-management.db` to the same location in the replacement project. Do not overwrite or delete the only copy.

## Project structure

```text
BankingManagementSystem/
├── Data/BankingDbContext.cs
├── Models/BankingModels.cs
├── Models/ExtendedModels.cs
├── Services/AccountingService.cs
├── Services/BankingService.cs
├── Services/CooperativeOperationsService.cs
├── Services/DatabaseInitializer.cs
├── Services/StandingInstructionWorker.cs
├── Pages/
│   ├── Index.cshtml
│   ├── Modules.cshtml
│   ├── Suite.cshtml
│   ├── Receipt.cshtml
│   ├── ShareCertificate.cshtml
│   ├── Login.cshtml
│   └── Shared/_Layout.cshtml
├── wwwroot/css/site.css
├── wwwroot/js/site.js
├── appsettings.json
└── BankingManagementSystem.csproj
```

## Verify locally

```powershell
dotnet restore
dotnet build
dotnet run --urls http://localhost:5000
```

The source package was reviewed and the SQLite table-creation DDL was exercised independently, but a .NET compilation/runtime test could not be executed in the authoring environment because the .NET SDK is not installed there. Build locally before using the application, and share any compiler error output for correction.
