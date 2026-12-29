# Contributing to Banking Management System

Thank you for contributing! This project is an ASP.NET Core 10.0 Razor Pages cooperative-banking prototype with strict double-entry accounting invariants and SQLite persistence.

## Development Setup

1. Install the **.NET 10 SDK** (`10.0.x`).
2. Clone the repository and restore packages:
   ```bash
   git clone https://github.com/pranav122005/BankingManagementSystem.git
   cd BankingManagementSystem
   dotnet restore BankingManagementSystem.slnx
   ```
3. Configure local seed credentials using `dotnet user-secrets` or environment variables (see [`.env.example`](.env.example)):
   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "Seed:AdminEmail" "admin@local.bank"
   dotnet user-secrets set "Seed:AdminPassword" "YourStrong@Pass123"
   ```
4. Build, test, and run:
   ```bash
   dotnet build BankingManagementSystem.slnx
   dotnet test BankingManagementSystem.slnx
   dotnet run --project BankingManagementSystem.csproj
   ```

## Commit & Pull Request Guidelines

- Follow **Conventional Commits** (`feat:`, `fix:`, `security:`, `perf:`, `refactor:`, `test:`, `docs:`, `ci:`, `chore:`).
- Keep commits atomic and meaningful — never commit `bin/`, `obj/`, `*.db*`, backups, or `.env` files.
- Ensure every balance-changing operation posts a balanced double-entry journal via `AccountingService.PostAsync` and writes an audit record.
- Add xUnit tests in `BankingManagementSystem.Tests` for any business-logic or bug-fix change.
- Verify CI passes (`dotnet build`, `dotnet test`, NuGet vulnerability check, and Docker build).

## Code Style

Formatting rules are enforced via [`.editorconfig`](.editorconfig). Prefer file-scoped namespaces, explicit role checks on server-side handlers, `AsNoTracking()` for read queries, and `CsvSanitizer` for all exported CSVs.
