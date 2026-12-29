# Local Setup & Developer Onboarding

## Prerequisites
- **.NET 10 SDK** (`10.0.x`)
- **Git**
- Optional: **Docker Desktop** for containerized testing

## Step-by-Step Setup

```powershell
# 1. Clone the repository
git clone https://github.com/pranav122005/BankingManagementSystem.git
cd BankingManagementSystem

# 2. Restore NuGet packages
dotnet restore BankingManagementSystem.slnx

# 3. Configure local admin account credentials (never commit secrets!)
dotnet user-secrets init
dotnet user-secrets set "Seed:AdminEmail" "admin@local.bank"
dotnet user-secrets set "Seed:AdminPassword" "ChangeMe@12345"

# 4. Run automated tests
dotnet test BankingManagementSystem.slnx

# 5. Start the development server
dotnet run --project BankingManagementSystem.csproj
```

Browse to **http://localhost:5000** and sign in with the email/password you configured in step 3.
