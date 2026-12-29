# Production Hardening Checklist

Complete every item before deploying beyond local demonstration:

- [ ] Generate unique, high-entropy `Seed__AdminPassword` and disable `Seed__Enabled` after initial boot.
- [ ] Configure `AllowedHosts` to exact production hostnames (remove `*`).
- [ ] Verify HTTPS termination and `X-Forwarded-Proto` at your reverse proxy.
- [ ] Mount a persistent, encrypted disk for `/data` (SQLite DB, backups, Data Protection keys).
- [ ] Schedule automated off-site encrypted backups of `/data/banking-management.db`.
- [ ] Review and resolve any remaining NuGet vulnerability advisories reported by `dotnet list package --vulnerable --include-transitive`.
- [ ] Enable 2FA/OTP and tamper-evident external audit log shipping.
- [ ] Complete maker-checker enforcement on all posting and approval flows.
- [ ] Replace `EnsureCreated` additive DDL with reviewed EF Core Migrations.
- [ ] Obtain independent security audit, accounting sign-off, and regulatory approval.
