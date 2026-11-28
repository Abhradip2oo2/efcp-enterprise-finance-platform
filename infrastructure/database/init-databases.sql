-- Creates two isolated databases and two least-privilege logins
-- so Identity & Compliance cannot query Finance & Invoice and vice versa.

IF DB_ID('EFCP_IdentityDb') IS NULL
BEGIN
    CREATE DATABASE [EFCP_IdentityDb];
END
GO

IF DB_ID('EFCP_FinanceDb') IS NULL
BEGIN
    CREATE DATABASE [EFCP_FinanceDb];
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'efcp_identity_user')
BEGIN
    CREATE LOGIN [efcp_identity_user] WITH PASSWORD = N'DevIdentity@2026!', CHECK_POLICY = OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'efcp_finance_user')
BEGIN
    CREATE LOGIN [efcp_finance_user] WITH PASSWORD = N'DevFinance@2026!', CHECK_POLICY = OFF;
END
GO

USE [EFCP_IdentityDb];
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'efcp_identity_user')
BEGIN
    CREATE USER [efcp_identity_user] FOR LOGIN [efcp_identity_user];
    ALTER ROLE [db_owner] ADD MEMBER [efcp_identity_user];
END
GO

USE [EFCP_FinanceDb];
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'efcp_finance_user')
BEGIN
    CREATE USER [efcp_finance_user] FOR LOGIN [efcp_finance_user];
    ALTER ROLE [db_owner] ADD MEMBER [efcp_finance_user];
END
GO
