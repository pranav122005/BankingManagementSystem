# Changelog

All notable changes to Banking Management System are documented here.
This project follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and Conventional Commits.

## [Unreleased]

### Added
- Minimal REST API endpoints under `/api/v1/*` with pagination, rate limiting, and `ProblemDetails` handling.
- `/health` and `/health/ready` SQLite connectivity health probes.
- Multi-stage non-root `Dockerfile`, `.dockerignore`, `docker-compose.yml`, and Render Blueprint (`render.yaml`).
- GitHub Actions CI (`ci.yml`) and Docker validation (`docker.yml`) workflows, plus Dependabot and issue/PR templates.
- `BankingManagementSystem.Tests` xUnit test suite covering calculators, accounting invariants, reversals, standing instructions, validation, and security helpers.
- Pure calculators (`LoanCalculator`, `DepositInterestCalculator`, `PayrollCalculator`), `MakerCheckerPolicy`, `DomainConstants`, `BankingValidators`, `PagedResult<T>`, `SafeFileName`, `ReferenceGenerator`, and `ReportHeaders`.
- Self-service `ChangePassword` page and modular `Data/Configurations/` entity mappings.
- `PayAgentCommissionAsync` workflow with GL journal posting (`2050` → `1000`/`1010`).
- Comprehensive docs: `ARCHITECTURE.md`, `CONTRIBUTING.md`, `SECURITY.md`, `docs/DEPLOYMENT.md`, `docs/API.md`, `docs/ACCOUNTING.md`, and `docs/SECURITY-CHECKLIST.md`.

### Security
- Removed hardcoded demo seed passwords from `DatabaseInitializer` in favor of `SeedOptions` environment variables.
- Added HTTP security headers middleware (CSP, `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`).
- Added RFC 4180 + formula-injection CSV sanitizer (`CsvSanitizer`) and `Cache-Control: no-store` on financial exports.
- Enforced RBAC checks on CSV export and report-generation handlers.
- Added missing unique constraints and performance indexes across SQLite tables.

### Fixed
- Fixed initial compilation errors (`CS8122` in `DatabaseInitializer`, `CS1061` in `CooperativeOperationsService`, `CS0103` in `ShareCertificate.cshtml`).
- Fixed standing instructions bypassing General Ledger posting.
- Fixed transaction reversals not filtering `JournalEntries` by `SourceType` and skipping Frozen/Inactive checks.
- Fixed `NullReferenceException` on optional `.Trim()` inputs across member profiles, investments, and branches.
- Fixed `DailyCollection` UI/service mode mismatch and wrong debit account (`1010` vs `1000`).
- Fixed loan EMI schedule calculation to use `OutstandingPrincipal` and `DisbursedAt`, and unified interest rate caps.
- Fixed payroll ignoring approved unpaid leave days.
- Fixed deposit term edits resetting `LastInterestDate`.
- Fixed standing instruction past-date CPU loop and deterministic `OrderBy` (`EF 10102`).
- Fixed UI issues (`.button-danger`, `ConfirmRestore` checkbox layout, `FullName[0]` guard, preselected `AccountStatus`, `930px` breakpoint, ARIA/keyboard handling, contrast & font sizing).
