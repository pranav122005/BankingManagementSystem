# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore dependencies as a separate layer for faster rebuilds
COPY BankingManagementSystem.csproj ./
RUN dotnet restore BankingManagementSystem.csproj

# Copy source and publish release build
COPY . .
RUN dotnet publish BankingManagementSystem.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Create persistent directories for SQLite DB, backups, and Data Protection keys
RUN mkdir -p /data /data/backups /data/keys \
    && chown -R app:app /app /data

ENV ASPNETCORE_ENVIRONMENT=Production \
    PORT=8080 \
    ConnectionStrings__BankingDatabase="Data Source=/data/banking-management.db;Cache=Shared;Foreign Keys=True" \
    DataProtection__KeysPath=/data/keys \
    Backups__Directory=/data/backups

COPY --from=build --chown=app:app /app/publish ./

USER app
EXPOSE 8080
VOLUME ["/data"]

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD curl -fsS http://127.0.0.1:${PORT}/health || exit 1

ENTRYPOINT ["dotnet", "BankingManagementSystem.dll"]
