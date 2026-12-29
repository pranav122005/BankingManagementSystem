# Deployment Guide

This application is an **ASP.NET Core 10.0 Razor Pages** server backed by **SQLite** and a background `StandingInstructionWorker`.

> **Why not Vercel?** Vercel hosts static frontends and short-lived serverless functions; it does not run long-lived ASP.NET Core processes or mount persistent SQLite disks. Use a container/App Service host with persistent storage instead.

## Option 1: Render (Recommended — Blueprint included)

1. Push this repository to GitHub.
2. In Render Dashboard, click **New → Blueprint** and select this repository.
3. Render automatically reads [render.yaml](../render.yaml) and provisions:
   - Docker Web Service on port `8080`
   - Health check at `/health`
   - 1 GB persistent disk mounted at `/data` (holds SQLite DB, backups, and Data Protection keys)
4. Set the secret environment variables prompted by Render:
   - `Seed__AdminEmail` (e.g. `admin@yourbank.org`)
   - `Seed__AdminPassword` (≥ 10 chars, upper, lower, digit, symbol)
5. Deploy. After first sign-in, change the seeded password and set `Seed__Enabled=false`.

## Option 2: Railway

1. Create a new project from this GitHub repo (Railway auto-detects `Dockerfile`).
2. Add a **Volume** mounted at `/data`.
3. Configure environment variables from [`.env.example`](../.env.example).
4. Set healthcheck path to `/health`.

## Option 3: Fly.io

1. Run `fly launch --no-deploy` (uses `Dockerfile`).
2. Create a persistent volume: `fly volumes create banking_data --size 1`.
3. Mount `banking_data` at `/data` in `fly.toml`, set `internal_port = 8080`, and configure `Seed__AdminEmail` / `Seed__AdminPassword` via `fly secrets set`.
4. Run `fly deploy`.

## Option 4: Azure App Service (Linux Container or .NET 10)

1. Create a Linux Web App running `.NET 10 (LTS)` or deploy the container image.
2. Set App Settings matching `.env.example`.
3. Enable **Always On** (so `StandingInstructionWorker` stays active) and store the SQLite file under `/home/data/banking-management.db`.

## Local Container Run

```bash
cp .env.example .env
# Set SEED_ADMIN_PASSWORD in .env
docker compose up --build
```

Open `http://localhost:8080` (health check: `http://localhost:8080/health`).

## Production Checklist

- Use strong, unique `Seed__AdminPassword` and disable `Seed__Enabled` after initial boot.
- Keep `/data` backed up off-site regularly.
- Enforce HTTPS at your platform's reverse proxy (`UseForwardedHeaders` is enabled).
- Remember this prototype is not certified core-banking software without independent audit and compliance sign-off.
