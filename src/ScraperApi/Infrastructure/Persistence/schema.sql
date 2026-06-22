-- InfoTrack Solicitor Finder — history schema (SQL Server / LocalDB)
-- Optional: only needed if you switch the EF Core provider from the default
-- in-memory store to SQL Server (see README "Database / persistence").
--
-- Usage (LocalDB):
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -i Infrastructure\Persistence\schema.sql
-- or run the contents in SQL Server Management Studio / Azure Data Studio.

IF DB_ID('ScraperHistory') IS NULL
BEGIN
	CREATE DATABASE [ScraperHistory];
END;
GO

USE [ScraperHistory];
GO

-- Snapshots: one row per solicitor captured for a location on a given run.
-- Later runs are diffed against the most recent prior run to detect newly
-- appeared firms (the "new solicitor" alert).
IF OBJECT_ID(N'dbo.Snapshots', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.Snapshots
	(
		Id          INT IDENTITY(1,1)   NOT NULL,
		Location    NVARCHAR(200)       NOT NULL,  -- lower-cased for matching
		NameKey     NVARCHAR(400)       NOT NULL,  -- lower-cased firm name (match key)
		DisplayName NVARCHAR(400)       NOT NULL,  -- firm name as displayed
		Rating      FLOAT               NULL,      -- 0-5, may be fractional
		ReviewCount INT                 NULL,
		CapturedAt  DATETIMEOFFSET      NOT NULL,  -- UTC run timestamp
		CONSTRAINT PK_Snapshots PRIMARY KEY CLUSTERED (Id)
	);
END;
GO

-- Supports per-location diffing (find prior firms for a location quickly).
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Snapshots_Location_NameKey')
BEGIN
	CREATE INDEX IX_Snapshots_Location_NameKey
		ON dbo.Snapshots (Location, NameKey);
END;
GO

-- Supports finding the most recent run.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Snapshots_CapturedAt')
BEGIN
	CREATE INDEX IX_Snapshots_CapturedAt
		ON dbo.Snapshots (CapturedAt);
END;
GO
