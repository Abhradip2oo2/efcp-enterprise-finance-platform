# Enterprise Financial Operations & Compliance Platform (EFCP)

Multi-tenant SaaS platform built with two strictly bounded .NET microservices and a shared React + TypeScript frontend.

## Architecture Overview

- **Identity & Compliance Service** (`backend/IdentityCompliance`) — Developer 1
  - Auth (RS256 JWT + Refresh Tokens), Multi-tenancy, Users, RBAC, Departments, Audit Logs, Notifications, Subscriptions.
  - Owns `EFCP_IdentityDb`.
- **Finance & Invoice Service** (`backend/FinanceInvoice`) — Developer 2
  - Vendors, Invoices, GST Calculation Engine (CGST/SGST/IGST), Approval Workflow Engine, Payments, Reports, Documents.
  - Owns `EFCP_FinanceDb`.
- **Integration Contracts** (`backend/Contracts/EFCP.Contracts`)
  - Shared versioned RabbitMQ event DTOs only (no business logic or domain entities).
- **Frontend** (`frontend/efcp-web`)
  - React + TypeScript + Vite + Tailwind CSS + TanStack Query + React Hook Form + Zod.
- **Infrastructure** (`infrastructure/`)
  - Docker Compose for SQL Server (isolated databases & logins), RabbitMQ, Redis, and Azurite.

## Quick Start (Local Development)

1. Copy `infrastructure/.env.example` to `infrastructure/.env` and customize local passwords.
2. Start infrastructure services:
   ```bash
   docker compose -f infrastructure/docker-compose.yml --env-file infrastructure/.env up -d sqlserver rabbitmq redis azurite
   ```
3. Build & test backend:
   ```bash
   dotnet build backend/EFCP.sln
   dotnet test backend/EFCP.sln
   ```
4. Run frontend:
   ```bash
   cd frontend/efcp-web
   npm install
   npm run dev
   ```
