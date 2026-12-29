# Troubleshooting Guide

## `dotnet` is not recognized after installing .NET 10 SDK
- Close and reopen your terminal so it picks up the updated system `PATH`.
- Or temporarily refresh in PowerShell:
  ```powershell
  $env:Path += ";C:\Program Files\dotnet"
  dotnet --info
  ```

## `Insufficient Cash in Hand control balance`
- Cash outflows (`Withdrawal`, `Cheque Payment`, `Share Redemption`, `Salary Payment`) check the posted GL debit balance of `1000` (Cash in Hand) or `1010` (Bank Current Account).
- Record verified opening funds via **Suite → Accounting → Manual Voucher**: Debit `1000` or `1010`, Credit `3990` (Opening Balance Clearing).

## Admin account not created on first startup
- In this hardened version, hardcoded default passwords were removed.
- Configure `Seed__AdminEmail` and `Seed__AdminPassword` via environment variables or `dotnet user-secrets` before starting the app.

## Build fails with `The process cannot access BankingManagementSystem.exe`
- Stop the running `dotnet run` server (`Ctrl+C`) before rebuilding into `bin/`.

## SQLite restore warnings
- Always sign out and sign back in after restoring a backup. The restore handler calls `SqliteConnection.ClearAllPools()` to avoid stale connections.
