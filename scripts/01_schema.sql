IF DB_ID('InsuranceDemo') IS NULL
    CREATE DATABASE InsuranceDemo;
GO

USE InsuranceDemo;
GO

IF OBJECT_ID('dbo.Customers') IS NULL
CREATE TABLE dbo.Customers
(
    CustomerId     int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
    CustomerNumber nvarchar(20)  NOT NULL CONSTRAINT UQ_Customers_CustomerNumber UNIQUE,
    FullName       nvarchar(100) NOT NULL,
    Email          nvarchar(200) NOT NULL,
    Phone          nvarchar(30)  NOT NULL,
    City           nvarchar(100) NOT NULL,
    DateOfBirth    date          NOT NULL
);
GO

IF OBJECT_ID('dbo.Policies') IS NULL
CREATE TABLE dbo.Policies
(
    PolicyId      int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Policies PRIMARY KEY,
    PolicyNumber  nvarchar(20)   NOT NULL CONSTRAINT UQ_Policies_PolicyNumber UNIQUE,
    CustomerId    int            NOT NULL CONSTRAINT FK_Policies_Customers REFERENCES dbo.Customers (CustomerId),
    PolicyType    nvarchar(20)   NOT NULL CONSTRAINT CK_Policies_PolicyType
                  CHECK (PolicyType IN ('Motor', 'Property', 'Travel', 'Liability')),
    StartDate     date           NOT NULL,
    EndDate       date           NOT NULL,
    AnnualPremium decimal(12, 2) NOT NULL,
    CoverageLimit decimal(12, 2) NOT NULL,
    Status        nvarchar(20)   NOT NULL CONSTRAINT CK_Policies_Status
                  CHECK (Status IN ('Active', 'Expired', 'Cancelled')),
    CONSTRAINT CK_Policies_Dates CHECK (EndDate > StartDate),
    INDEX IX_Policies_CustomerId (CustomerId)
);
GO

IF OBJECT_ID('dbo.Claims') IS NULL
CREATE TABLE dbo.Claims
(
    ClaimId        int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Claims PRIMARY KEY,
    ClaimNumber    nvarchar(20)   NOT NULL CONSTRAINT UQ_Claims_ClaimNumber UNIQUE,
    PolicyId       int            NOT NULL CONSTRAINT FK_Claims_Policies REFERENCES dbo.Policies (PolicyId),
    IncidentDate   date           NOT NULL,
    ReportedDate   date           NOT NULL,
    Description    nvarchar(500)  NOT NULL,
    ClaimedAmount  decimal(12, 2) NOT NULL,
    ApprovedAmount decimal(12, 2) NULL,
    Status         nvarchar(20)   NOT NULL CONSTRAINT CK_Claims_Status
                   CHECK (Status IN ('Submitted', 'InReview', 'Approved', 'Rejected', 'Paid')),
    CONSTRAINT CK_Claims_Dates CHECK (ReportedDate >= IncidentDate),
    INDEX IX_Claims_PolicyId (PolicyId)
);
GO
