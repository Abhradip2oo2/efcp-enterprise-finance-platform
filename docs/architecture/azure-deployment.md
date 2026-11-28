# Azure Deployment & CI/CD Architecture

## Target Topology
- **Compute:** Azure Container Apps (`efcp-identity-api`, `efcp-finance-api`, `efcp-web`) in one Container Apps Environment.
- **Databases:** Azure SQL Server hosting two strictly separated databases (`EFCP_IdentityDb`, `EFCP_FinanceDb`) provisioned via [main.bicep](file:///c:/Projects/Big4project/infrastructure/azure/main.bicep).
- **Caching & Documents:** Azure Cache for Redis + Azure Blob Storage (`allowBlobPublicAccess: false`, tenant-prefixed blob paths `{tenantId}/...`).
- **Secrets:** Stored in Azure Key Vault / Container App secrets (`Jwt__PrivateKeyPem`, `ConnectionStrings__*`, `InternalAuth__ApiKey`).
- **CI/CD:**
  - `.github/workflows/ci-backend.yml`: Restores, builds, and runs all xUnit unit & integration tests on PRs touching `backend/**`.
  - `.github/workflows/ci-frontend.yml`: Runs `tsc -b && vite build` and Vitest on PRs touching `frontend/efcp-web/**`.
  - `.github/workflows/cd-azure.yml`: Uses GitHub OIDC (`azure/login@v2`) to build & push Docker images to ACR and roll out Container Apps on `main`.
