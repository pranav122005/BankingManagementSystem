## Summary

<!-- Briefly explain what this PR changes and why. -->

## Type of Change

- [ ] Bug fix (`fix:`)
- [ ] New feature (`feat:`)
- [ ] Security improvement (`security:`)
- [ ] Performance optimization (`perf:`)
- [ ] Refactoring (`refactor:`)
- [ ] Tests (`test:`)
- [ ] Documentation / CI / Deployment (`docs:`, `ci:`, `chore:`)

## Checklist

- [ ] `dotnet build BankingManagementSystem.slnx` succeeds with 0 errors
- [ ] `dotnet test BankingManagementSystem.slnx` passes
- [ ] Balance-changing operations post balanced double-entry journals via `AccountingService`
- [ ] Server-side role checks enforced on new handlers/endpoints
- [ ] No secrets, `.db` files, or local backups included
