# Banking Management System

[![CI](https://github.com/pranav122005/BankingManagementSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/pranav122005/BankingManagementSystem/actions/workflows/ci.yml)
[![Docker Image](https://github.com/pranav122005/BankingManagementSystem/actions/workflows/docker.yml/badge.svg)](https://github.com/pranav122005/BankingManagementSystem/actions/workflows/docker.yml)

A cooperative-bank operations system built with **ASP.NET Core 10.0 Razor Pages, Minimal REST APIs, Entity Framework Core 10.0, ASP.NET Core Identity, and SQLite**. It implements double-entry general ledger accounting, member & account workflows, deposits, lending with reducing-balance EMI schedules, shares/certificates/dividends, cheque operations, payroll with unpaid-leave deductions, daily collections, investments, branch registers, standing instructions, and CSV/printable reporting.

> **Use Limitation:** This is a development and demonstration prototype, not certified core-banking software. Do not use it to hold real customer funds, submit regulatory returns, or store live identity documents without independent security audit, accounting reconciliation, compliance review, and jurisdictional approval.

## Key Features

- **Core Banking & Accounting:** Double-entry GL with 21 seeded Chart of Accounts, balanced journal validation, cash/bank control balance guards, `SourceType`-scoped reversals, trial balance, P&L, balance sheet, daybook, and cashbook exports.
- **Members, Deposits & Lending:** Member onboarding & registry profiles, Savings/Current/RD/FD accounts, daily pro-rata simple interest accrual (`DepositInterestCalculator`), maturity/auto-renewal, loan origination, reducing-balance EMI schedule generation (`LoanCalculator`), and sequential repayment.
- **Shares, Cheques & Payroll:** Share classes, certificates, printable share certificate layout, transfer approvals, dividends, cheque books with overlap detection, stop-payments, employee master, leave management, monthly payroll with unpaid-leave pro-rata deductions (`PayrollCalculator`), and agent commission payout.
- **Standing Instructions & Background Worker:** Daily/weekly/monthly transfers executed by `StandingInstructionWorker` with deterministic ordering, GL posting, and retryable insufficient-balance handling.
- **Authenticated REST API & Health Probes:** `/api/v1/*` Minimal API endpoints with pagination, rate limiting, `ProblemDetails` exception handling, plus `/health` and `/health/ready` SQLite connectivity checks.
- **Security Hardening:** Env-driven seeding (no hardcoded production passwords), role-based policies on exports and report runs, `Cache-Control: no-store` on financial exports, formula-safe CSV escaping (`CsvSanitizer`), defensive HTTP security headers, cookie hardening, and non-root Docker execution.
- **Testing & CI/CD:** xUnit unit and SQLite in-memory tests in `BankingManagementSystem.Tests/`, GitHub Actions CI + Docker validation, Render Blueprint (`render.yaml`), and `docker-compose.yml`.

## Requirements

- **.NET 10 SDK** (`10.0.x`)
- Windows, macOS, or Linux
- SQLite is bundled — no external SQL Server required

## Quick Start (Local)

```powershell
git clone https://github.com/pranav122005/BankingManagementSystem.git
cd BankingManagementSystem
dotnet restore BankingManagementSystem.slnx
```

Configure initial admin credentials using `dotnet user-secrets` or environment variables (see [`.env.example`](.env.example)):

```powershell
dotnet user-secrets init
dotnet user-secrets set "Seed:AdminEmail" "admin@local.bank"
dotnet user-secrets set "Seed:AdminPassword" "YourStrong@Pass123"
```

*(Passwords must be at least 10 characters with uppercase, lowercase, a digit, and a symbol.)*

Build, test, and run:

```powershell
dotnet build BankingManagementSystem.slnx
dotnet test BankingManagementSystem.slnx
dotnet run --project BankingManagementSystem.csproj
```

Open **http://localhost:5000** in your browser. Health endpoints: `/health` and `/health/ready`.

## Run with Docker

```bash
cp .env.example .env
# Edit .env and set SEED_ADMIN_PASSWORD
docker compose up --build
```

Open **http://localhost:8080**.

## Deployment

See **[docs/DEPLOYMENT.md](docs/DEPLOYMENT.md)** for step-by-step instructions covering:
- **Render** (recommended — [`render.yaml`](render.yaml) blueprint with persistent disk at `/data`)
- **Railway**
- **Fly.io**
- **Azure App Service**

> Vercel does not natively run long-lived ASP.NET Core processes with persistent SQLite storage.

## Roles & Access Control

| Role | Capabilities |
|---|---|
| **Teller** | Day-to-day member/account operations, transactions, collections, cheque presentment |
| **Manager** | Teller permissions plus approvals, loans, vouchers, reversals, payroll, branch ops, report generation/exports |
| **Administrator** | Manager permissions plus staff account management and database restore |
| **Auditor** | Read-only screens, registers, and CSV report exports |

## REST API Endpoints

All `/api/v1/*` endpoints require an authenticated session cookie.

- `GET /health` — liveness probe (anonymous)
- `GET /health/ready` — readiness probe checking SQLite connectivity (anonymous)
- `GET /api/v1/dashboard` — KPI summary
- `GET /api/v1/members?search=&page=1&pageSize=25` — paginated member directory
- `GET /api/v1/accounts?memberId=&status=&page=1&pageSize=25` — paginated accounts
- `GET /api/v1/transactions?accountId=&page=1&pageSize=25` — paginated transactions
- `GET /api/v1/transactions/{id}/receipt` — receipt JSON
- `GET /api/v1/loans/{id}/schedule` — loan EMI schedule
- `GET /api/v1/branches` — branch register
- `GET /api/v1/accounting/trial-balance` — trial balance (`ReportExport` policy)

## Project Structure

```text
BankingManagementSystem/
├── Api/BankingApiEndpoints.cs           # Authenticated /api/v1 Minimal APIs
├── Data/BankingDbContext.cs             # EF Core context + minor-unit value converters
├── Infrastructure/                      # SecurityHeaders, CsvSanitizer, ExceptionHandler, AuthPolicies, HealthCheck
├── Models/                              # Core & extended domain entities
├── Pages/                               # Razor Pages UI (Index, Login, Modules, Suite, Receipt, ShareCertificate)
├── Services/                            # Accounting, Banking, CooperativeOps, Calculators, Audit, Seeder, Worker
├── BankingManagementSystem.Tests/       # xUnit unit & SQLite in-memory tests
├── .github/workflows/                   # CI (build/test/audit) & Docker build validation
├── docs/DEPLOYMENT.md                   # Cloud hosting guide
├── Dockerfile & docker-compose.yml      # Containerization
├── render.yaml                          # Render Blueprint
├── ARCHITECTURE.md                      # System design & invariants
├── CONTRIBUTING.md                      # Contributor workflow
├── SECURITY.md                          # Security policy & reporting
├── REQUIREMENTS-COVERAGE.md             # Feature coverage matrix
├── .env.example                         # Environment variable template
└── BankingManagementSystem.slnx         # .NET 10 solution file
```

## Documentation

- [ARCHITECTURE.md](ARCHITECTURE.md) — system design, double-entry invariants, and API surface
- [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) — Render, Railway, Fly.io, Azure App Service guides
- [CONTRIBUTING.md](CONTRIBUTING.md) — local setup and contribution conventions
- [SECURITY.md](SECURITY.md) — security controls and vulnerability reporting
- [REQUIREMENTS-COVERAGE.md](REQUIREMENTS-COVERAGE.md) — brochure requirement coverage matrix
