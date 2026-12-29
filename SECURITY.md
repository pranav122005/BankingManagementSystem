# Security Policy

## Scope & Operational Notice

This repository is a **development and demonstration prototype**, not certified core-banking software. Do **not** use it to store real customer PII, hold real funds, or submit statutory regulatory filings without an independent security audit, penetration test, compliance review, and hardening.

## Security Controls Implemented

- **Authentication & Lockout:** ASP.NET Core Identity with 10+ character complexity policy (upper, lower, digit, symbol), account lockout after 5 failed attempts, and `IsEnabled` session validation on every request.
- **No Hardcoded Production Secrets:** Seeding is disabled by default in `appsettings.Production.json` (`Seed:Enabled=false`) and driven via environment variables (`Seed__AdminEmail`, `Seed__AdminPassword`).
- **Role-Based Authorization:** Server-side role checks across write handlers, CSV exports (`Admin`, `Manager`, `Auditor`), and report generation (`Admin`, `Manager`).
- **CSV Formula Injection Protection:** All exported CSV files are sanitized via `CsvSanitizer` (CWE-1236) and served with `Cache-Control: no-store`.
- **HTTP Security Headers & Rate Limiting:** CSP, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `Permissions-Policy`, and fixed-window rate limiting on API and auth routes.
- **Cookie & Proxy Hardening:** `HttpOnly`, `SameSite=Lax`, `SecurePolicy=Always` outside Development, `UseForwardedHeaders`, and persistent Data Protection key storage.
- **Container Hardening:** Multi-stage Dockerfile running as non-root `app` user.

## Reporting a Vulnerability

If you discover a security vulnerability, please **do not** open a public issue containing exploit details. Contact the repository maintainer privately via GitHub Security Advisories (`Security` → `Report a vulnerability`).

Please include:
1. Affected file/route/endpoint.
2. Steps to reproduce or proof of concept.
3. Potential impact and suggested remediation.
