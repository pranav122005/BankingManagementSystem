# REST API Reference

All `/api/v1/*` endpoints require an authenticated ASP.NET Core Identity cookie and are protected by fixed-window rate limiting (`120 req/min`). Errors return RFC 7807 `ProblemDetails`.

## Health Probes (Anonymous)

### `GET /health`
Liveness check — confirms the web server process is responding.

### `GET /health/ready`
Readiness check — executes `SELECT 1` against SQLite via `SqliteHealthCheck`.

## Authenticated Banking Endpoints

| Endpoint | Query Parameters | Authorization |
|---|---|---|
| `GET /api/v1/dashboard` | — | Any authenticated role |
| `GET /api/v1/members` | `search`, `page` (default `1`), `pageSize` (`1–100`) | Any authenticated role |
| `GET /api/v1/accounts` | `memberId`, `status`, `page`, `pageSize` | Any authenticated role |
| `GET /api/v1/transactions` | `accountId`, `page`, `pageSize` | Any authenticated role |
| `GET /api/v1/transactions/{id}/receipt` | `id` (`long`) | Any authenticated role |
| `GET /api/v1/loans/{id}/schedule` | `id` (`int`) | Any authenticated role |
| `GET /api/v1/branches` | — | Any authenticated role |
| `GET /api/v1/accounting/trial-balance` | — | `ReportExport` (`Admin`, `Manager`, `Auditor`) |

## Example Paginated Response

```json
{
  "page": 1,
  "pageSize": 25,
  "total": 42,
  "totalPages": 2,
  "items": [
    {
      "id": 1,
      "memberNumber": "MBR-261229-123456",
      "fullName": "Asha Patil",
      "status": "Active"
    }
  ]
}
```
