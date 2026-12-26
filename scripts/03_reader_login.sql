-- The password variable is supplied by initialize-db.ps1 through an environment variable.
IF SUSER_ID('insurance_reader') IS NULL
    CREATE LOGIN insurance_reader WITH PASSWORD = '$(INSURANCE_SQL_READER_PASSWORD)';
ELSE
    ALTER LOGIN insurance_reader WITH PASSWORD = '$(INSURANCE_SQL_READER_PASSWORD)';
GO

USE InsuranceDemo;
GO

IF USER_ID('insurance_reader') IS NULL
    CREATE USER insurance_reader FOR LOGIN insurance_reader;
GO

GRANT SELECT ON dbo.Customers TO insurance_reader;
GRANT SELECT ON dbo.Policies  TO insurance_reader;
GRANT SELECT ON dbo.Claims    TO insurance_reader;
GO
