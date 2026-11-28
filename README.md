# Enterprise Financial Operations & Compliance Platform (EFCP)

A production-style, multi-tenant B2B SaaS platform built with **two strictly bounded .NET Clean Architecture microservices** and a shared **React + TypeScript** web application. Designed to simulate enterprise financial operations, GST invoice processing, configurable multi-level approval workflows, and compliance auditing.

---

## Table of Contents
- [Architecture Overview](#architecture-overview)
- [Key Features](#key-features)
- [Technology Stack](#technology-stack)
- [Repository Structure](#repository-structure)
- [How to Launch Locally](#how-to-launch-locally)
  - [Option A: Full Stack with Docker Compose (Recommended)](#option-a-full-stack-with-docker-compose-recommended)
  - [Option B: Native Local Launch (SQL Server Express / LocalDB)](#option-b-native-local-launch-sql-server-express--localdb)
- [First-Time Walkthrough & Sample Data](#first-time-walkthrough--sample-data)
- [Running Automated Tests](#running-automated-tests)
- [CI/CD & Azure Deployment](#cicd--azure-deployment)

---

## Architecture Overview

EFCP enforces strict microservice boundaries: **each service owns its own ASP.NET Core Web API, Clean Architecture layers, SQL Server database, EF Core `DbContext`, and migrations**. Zero cross-database queries or shared domain entities exist.

```mermaid
flowchart LR
    WEB["React + TS Web SPA (Vite :5173)"]
    ID["Identity & Compliance API (:5101)"]
    FIN["Finance & Invoice API (:5102)"]
    ID_DB[("EFCP_IdentityDb")]
    FIN_DB[("EFCP_FinanceDb")]
    RMQ["RabbitMQ (efcp.events + DLQ)"]
    REDIS["Redis Cache"]
    BLOB["Azure Blob Storage / Azurite"]

    WEB -->|"Auth, Org, Audit, Subs"| ID
    WEB -->|"Vendors, Invoices, Approvals, Reports"| FIN
    ID <--> ID_DB
    FIN <--> FIN_DB
    FIN <--> REDIS
    FIN <--> BLOB
    ID <-->|"Outbox & Idempotent Consumer"| RMQ
    FIN <-->|"Outbox & Idempotent Consumer"| RMQ
    FIN -.->|"JWKS Public Key + Internal Entitlement Fallback"| ID
```

| Microservice | Ownership | Database | Core Responsibilities |
|---|---|---|---|
| **Identity & Compliance** | Developer 1 | `EFCP_IdentityDb` | `RS256` JWT + JWKS, Refresh Token Rotation & Reuse Detection, Multi-Tenancy, Users, RBAC, Departments, Append-Only Audit Logs, Notifications, Subscription Plans |
| **Finance & Invoice** | Developer 2 | `EFCP_FinanceDb` | Vendor Onboarding & Verification, Invoice Lifecycle State Machine, Deterministic `decimal` GST Engine, Multi-Level Approval Workflows, Payments, Excel/PDF Reports, Blob Documents |
| **EFCP.Contracts** | Shared | — | Versioned RabbitMQ `IntegrationEventEnvelope<T>` DTOs only (no business logic) |

---

## Key Features

- **Multi-Tenancy & Isolation:** `TenantId` resolved exclusively from validated `RS256` JWT claims (`TenantResolutionMiddleware`), enforced automatically via EF Core Global Query Filters (`ITenantEntity`) and `SaveChangesAsync` write guards.
- **Asymmetric Auth (`RS256` + JWKS):** Identity signs short-lived access tokens (`15m`) and exposes `/.well-known/jwks.json`; Finance verifies tokens offline with zero per-request auth calls. Refresh tokens use SHA-256 hashing, rotation, and reuse detection.
- **RBAC Policy Engine:** 7 roles (`SuperAdmin`, `OrganizationAdmin`, `FinanceManager`, `DepartmentManager`, `Employee`, `Auditor`, `Vendor`) and 21 granular permission codes enforced via `[RequirePermission("...")]`.
- **GST Calculation Engine:** Base-10 `decimal` math (`MidpointRounding.AwayFromZero`) computing intra-state `CGST + SGST` (with exact odd-paise reconciliation) vs. inter-state `IGST` *(learning/simulation engine, not a certified GSTN product)*.
- **Configurable Approval Engine:** Sequential and parallel `StepOrder` approval routing by invoice amount thresholds, department, and role, with delegation, SLA tracking (Hangfire), and `ChangesRequested` → `Draft` resubmission.
- **Reliability Patterns:** `Idempotency-Key` support on invoice creation, Transactional Outbox publishers, Idempotent RabbitMQ consumers (`ProcessedEvents` deduplication + DLQ), Redis caching, optimistic concurrency (`RowVersion`), and RFC 7807 `ProblemDetails`.
- **Exports & Documents:** ClosedXML `.xlsx` and QuestPDF `.pdf` financial reports + tenant-isolated Azure Blob Storage (Azurite locally).

---

## Technology Stack

- **Backend:** C#, ASP.NET Core Web API, `.NET 9.0` *(aligned with local SDK `9.0.301`; upgradeable to `net10.0` in `backend/Directory.Build.props`)*, Entity Framework Core `9.0.5`, SQL Server, FluentValidation, Serilog, Hangfire, ClosedXML, QuestPDF, RabbitMQ.Client, Azure.Storage.Blobs.
- **Frontend:** React 18, TypeScript, Vite, Tailwind CSS, React Router, TanStack Query, Axios, React Hook Form, Zod, Recharts, Lucide React.
- **Testing:** xUnit, FluentAssertions `7.0.0`, Moq, `WebApplicationFactory`, Vitest, React Testing Library.
- **Infrastructure:** Docker Compose, SQL Server 2022, RabbitMQ 3.13 Management, Redis 7.4, Azurite, GitHub Actions, Azure Bicep.

---

## Repository Structure

```text
├── .github/workflows/                 # CI/CD pipelines (backend, frontend, Azure CD)
├── backend/
│   ├── EFCP.sln                       # Root solution with Central Package Management
│   ├── Directory.Build.props
│   ├── Directory.Packages.props
│   ├── Contracts/EFCP.Contracts/      # Versioned RabbitMQ event DTOs
│   ├── IdentityCompliance/            # Domain, Application, Infrastructure, API, Tests
│   └── FinanceInvoice/                # Domain, Application, Infrastructure, API, Tests
├── frontend/efcp-web/                 # React + TypeScript + Vite SPA
├── infrastructure/
│   ├── docker-compose.yml             # Full containerized stack
│   ├── docker/                        # Service & Nginx Dockerfiles
│   ├── database/init-databases.sql    # Separate EFCP_IdentityDb & EFCP_FinanceDb logins
│   ├── rabbitmq/definitions.json      # efcp.events topic exchange & DLQ
│   ├── redis/redis.conf
│   └── azure/main.bicep               # Azure Container Apps, SQL, Redis, Storage Bicep
└── docs/                              # Git workflow, API/Event contract notes, Azure docs
```

---

## How to Launch Locally

### Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (`9.0.x`)
- [Node.js 22+](https://nodejs.org/) & `npm`
- **Either** [Docker Desktop](https://www.docker.com/products/docker-desktop/) (Option A) **or** local SQL Server / SQL Server Express (Option B)

---

### Option A: Full Stack with Docker Compose (Recommended)

Runs SQL Server 2022 (with isolated databases & logins), RabbitMQ, Redis, Azurite, both .NET APIs, and the Nginx React frontend.

1. Create your local `.env` file from the template:
   ```powershell
   Copy-Item infrastructure\.env.example infrastructure\.env
   ```
2. Build and start all services:
   ```powershell
   docker compose -f infrastructure/docker-compose.yml --env-file infrastructure/.env up --build -d
   ```
3. Access the platform:
   - **Web App:** http://localhost:5173
   - **Identity API Swagger:** http://localhost:5101/swagger
   - **Finance API Swagger:** http://localhost:5102/swagger
   - **RabbitMQ Management UI:** http://localhost:15672 (`efcp_mq` / `DevRabbit@2026!`)

To stop containers:
```powershell
docker compose -f infrastructure/docker-compose.yml down
```

---

### Option B: Native Local Launch (SQL Server Express / LocalDB)

Ideal when running without Docker (uses local SQL Server `.\SQLEXPRESS` with in-memory fallbacks for cache/blob storage and disables RabbitMQ/Hangfire by default).

1. **Apply EF Core migrations to both databases** (replace `lpc:.\SQLEXPRESS` with `(localdb)\MSSQLLocalDB` if using LocalDB):
   ```powershell
   dotnet ef database update --project backend/IdentityCompliance/EFCP.IdentityCompliance.Infrastructure --startup-project backend/IdentityCompliance/EFCP.IdentityCompliance.API --connection "Server=lpc:.\SQLEXPRESS;Database=EFCP_IdentityDb;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False"

   dotnet ef database update --project backend/FinanceInvoice/EFCP.FinanceInvoice.Infrastructure --startup-project backend/FinanceInvoice/EFCP.FinanceInvoice.API --connection "Server=lpc:.\SQLEXPRESS;Database=EFCP_FinanceDb;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False"
   ```

2. **Terminal 1 — Start Identity & Compliance API (`:5101`):**
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   dotnet run --no-launch-profile --project backend/IdentityCompliance/EFCP.IdentityCompliance.API -- --urls http://localhost:5101 --ConnectionStrings:IdentityDb="Server=lpc:.\SQLEXPRESS;Database=EFCP_IdentityDb;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False" --Jwt:AllowEphemeralKey=true
   ```

3. **Terminal 2 — Start Finance & Invoice API (`:5102`):**
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   dotnet run --no-launch-profile --project backend/FinanceInvoice/EFCP.FinanceInvoice.API -- --urls http://localhost:5102 --ConnectionStrings:FinanceDb="Server=lpc:.\SQLEXPRESS;Database=EFCP_FinanceDb;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False" --Jwt:JwksUri="http://localhost:5101/.well-known/jwks.json"
   ```

4. **Terminal 3 — Start React Frontend (`:5173`):**
   ```powershell
   cd frontend/efcp-web
   npm install
   npm run dev
   ```

5. Open **http://localhost:5173/register** in your browser.

---

## First-Time Walkthrough & Sample Data

1. **Register Organization** at http://localhost:5173/register:
   - **Organization Name:** `Apex Enterprise Solutions Pvt Ltd`
   - **Workspace Slug:** `apex-enterprise`
   - **GST State Code:** `27`
   - **Admin Name:** `Aarav Mehta`
   - **Admin Email:** `aarav.mehta@apex.in`
   - **Password:** `ApexAdmin@2026` *(requires 8+ chars, uppercase, lowercase, digit, and special character)*
2. **Create Departments** (`Organization & Compliance → Departments`): e.g., `Finance Operations` (`FIN`).
3. **Register & Verify a Vendor** (`Finance Operations → Vendors`):
   - Legal Name: `Sahyadri Tech Consulting Pvt Ltd` · GSTIN: `27AABCS1429B1Z5` · PAN: `AABCS1429B` · State: `27` · Email: `billing@sahyadritech.in`
   - Open the vendor and click **Verify Vendor**.
4. **Create & Submit an Invoice** (`Invoices → + New Invoice`):
   - Invoice #: `INV-2026-1001` · Qty: `2` · Unit Price: `25000` · GST: `18%` (Total: `₹59,000` with CGST/SGST split).
   - Submit the invoice, record a payment, download Excel/PDF reports, and inspect the immutable **Audit Logs**.

---

## Running Automated Tests

### Backend (32 tests across both microservices)
```powershell
dotnet test backend/EFCP.sln
```
Includes domain unit tests (GST odd-paise rounding, invoice state machine), EF Core query filter & write-guard isolation tests, `RS256`/refresh-reuse integration tests, cross-tenant HTTP `404` tests, workflow routing, idempotency, payments, documents, and Excel/PDF exports.

### Frontend (TypeScript build + Vitest)
```powershell
cd frontend/efcp-web
npm run build
npm test
```

---

## CI/CD & Azure Deployment

- **CI Workflows:** [.github/workflows/ci-backend.yml](.github/workflows/ci-backend.yml) and [.github/workflows/ci-frontend.yml](.github/workflows/ci-frontend.yml) automatically build and run tests on pushes/PRs to `main` and `develop`.
- **CD & Infrastructure:** [infrastructure/azure/main.bicep](infrastructure/azure/main.bicep) and [.github/workflows/cd-azure.yml](.github/workflows/cd-azure.yml) target Azure Container Apps, Azure SQL (two separate databases), Azure Cache for Redis, Azure Blob Storage, and Log Analytics. See [docs/architecture/azure-deployment.md](docs/architecture/azure-deployment.md) for details.
