# Architecture Overview

## High-Level Design

Banking Management System follows a layered **ASP.NET Core 10.0 Razor Pages + Minimal API** architecture backed by **Entity Framework Core 10.0** and **SQLite** (integer minor-unit / paise value conversion for all `decimal` monetary fields).

```text
Browser / API Client
        │
        ▼
┌──────────────────────────────────────────────────────────┐
│  ASP.NET Core Middleware Pipeline                        │
│  ForwardedHeaders → SecurityHeaders → RateLimiter →      │
│  Authentication (Identity Cookie) → Authorization (RBAC) │
└──────────────┬───────────────────────────┬───────────────┘
               │                           │
               ▼                           ▼
      Razor Pages UI                Minimal REST API
  (Index, Modules, Suite,        (/api/v1/* + /health*)
   Login, Receipt, Cert)                   │
               │                           │
               └─────────────┬─────────────┘
                             ▼
┌──────────────────────────────────────────────────────────┐
│  Domain & Application Services                           │
│  - AccountingService (Double-entry GL + COA control)     │
│  - BankingService (Members, Accounts, Txns, Loans, SIs)  │
│  - CooperativeOperationsService (Deposits, EMI, Cheques, │
│    Payroll, Shares, Dividends, Charges, Collections,     │
│    Investments, Branches, External Payment Sandbox)      │
│  - Pure Calculators: LoanCalculator,                     │
│    DepositInterestCalculator, PayrollCalculator          │
│  - AuditService (TimeProvider-backed centralized logs)   │
│  - StandingInstructionWorker (1-min Hosted Background)   │
└────────────────────────────┬─────────────────────────────┘
                             ▼
┌──────────────────────────────────────────────────────────┐
│  EF Core 10.0 + SQLite (BankingDbContext)                │
│  21 seeded Chart of Accounts · Foreign Keys enforced     │
│  All decimal values stored as integer minor units (x100) │
└──────────────────────────────────────────────────────────┘
```

## Key Invariants

1. **Double-Entry Balance:** Every journal posted through `AccountingService.PostAsync` must have ≥ 2 lines, strictly positive single-sided debit or credit per line, and exact equality (`Sum(Debit) == Sum(Credit)`).
2. **Cash/Bank Control Balance:** Outflows crediting `1000` (Cash in Hand) or `1010` (Bank Current Account) cannot exceed the account's posted debit balance.
3. **Minor-Unit Currency Storage:** `BankingDbContext` applies an EF Core `ValueConverter<decimal, long>` (`* 100`, rounded `AwayFromZero`) across all `decimal` properties to avoid floating-point drift.
4. **SourceType-Scoped Reversals:** Transaction reversals locate the original journal by both `SourceType` and `SourceId`, mark the original journal `Reversed`, enforce active account checks, and post an exact mirror journal.
5. **Deterministic Scheduling:** `StandingInstructionWorker` processes due instructions ordered by `(NextRunAt, Id)`, posts balanced GL entries, and keeps insufficient-balance runs retryable.

## API Surface

| Endpoint | Method | Policy | Description |
|---|---|---|---|
| `/health` | GET | Anonymous | Liveness probe |
| `/health/ready` | GET | Anonymous | Readiness probe (verifies SQLite `SELECT 1`) |
| `/api/v1/dashboard` | GET | Authenticated | KPI summary |
| `/api/v1/members` | GET | Authenticated | Paginated, searchable member directory |
| `/api/v1/accounts` | GET | Authenticated | Paginated account register |
| `/api/v1/transactions` | GET | Authenticated | Paginated transaction history |
| `/api/v1/transactions/{id}/receipt` | GET | Authenticated | Transaction receipt JSON |
| `/api/v1/loans/{id}/schedule` | GET | Authenticated | Loan EMI installment schedule |
| `/api/v1/branches` | GET | Authenticated | Branch directory |
| `/api/v1/accounting/trial-balance` | GET | `ReportExport` | General Ledger trial balance & balance check |

## Future Decomposition Targets

- Split `Pages/Suite.cshtml.cs` and `Services/CooperativeOperationsService.cs` into cohesive per-domain pages and service interfaces.
- Replace additive `EnsureCreated` DDL with EF Core Migrations once production schema versioning begins.
- Add optimistic concurrency tokens (`RowVersion`) and multi-instance job coordination for horizontal scaling.
