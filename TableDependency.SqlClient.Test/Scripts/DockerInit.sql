-- Create the test database
IF DB_ID('TableDependencyDB') IS NULL
    CREATE DATABASE [TableDependencyDB];
GO

-- Enable Service Broker (required by SqlTableDependency)
IF EXISTS (SELECT 1 FROM sys.databases WHERE name = 'TableDependencyDB' AND is_broker_enabled = 0)
    ALTER DATABASE [TableDependencyDB] SET ENABLE_BROKER WITH ROLLBACK IMMEDIATE;
GO

-- Create the Test_User login if it doesn't exist (server-level, must run in master)
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'Test_User')
    CREATE LOGIN [Test_User] WITH PASSWORD = 'Strong!Passw0rd123', CHECK_POLICY = OFF;
GO

-- Server-scoped grants (must run in master context)
GRANT ALTER TRACE TO [Test_User];
GO

-- Switch to the test database for database-scoped operations
USE [TableDependencyDB];
GO

-- Create the database user
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'Test_User')
    CREATE USER [Test_User] FOR LOGIN [Test_User];
GO

-- Grant database-level permissions needed for SqlTableDependency
ALTER ROLE [db_owner] ADD MEMBER [Test_User];
GO

GRANT SUBSCRIBE QUERY NOTIFICATIONS TO [Test_User];
GO

GRANT CREATE PROCEDURE TO [Test_User];
GO

GRANT CREATE SERVICE TO [Test_User];
GO

GRANT CREATE TABLE TO [Test_User];
GO

GRANT REFERENCES ON CONTRACT::[DEFAULT] TO [Test_User];
GO

GRANT CONTROL ON SCHEMA::[dbo] TO [Test_User];
GO

GRANT SELECT TO [Test_User];
GO

GRANT INSERT TO [Test_User];
GO

GRANT UPDATE TO [Test_User];
GO

GRANT DELETE TO [Test_User];
GO
