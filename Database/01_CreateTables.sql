-- No Dues Enhancement System Database Schema
-- SQL Server Database Creation Script

USE master;
GO

-- Create Database
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'NoDuesSystemDB')
BEGIN
    CREATE DATABASE NoDuesSystemDB;
END
GO

USE NoDuesSystemDB;
GO

-- 1. Roles Table
CREATE TABLE Roles (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE,
    Description NVARCHAR(255),
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

-- 2. Users Table (Extended Identity)
CREATE TABLE Users (
    Id NVARCHAR(450) PRIMARY KEY, -- Identity UserId
    EmployeeId NVARCHAR(50) NOT NULL UNIQUE,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(256) NOT NULL UNIQUE,
    PhoneNumber NVARCHAR(20),
    Department NVARCHAR(100),
    Designation NVARCHAR(100),
    JoiningDate DATE,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

-- 3. User Roles Mapping
CREATE TABLE UserRoles (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId NVARCHAR(450) NOT NULL,
    RoleId INT NOT NULL,
    AssignedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    AssignedBy NVARCHAR(450),
    IsActive BIT NOT NULL DEFAULT 1,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    FOREIGN KEY (RoleId) REFERENCES Roles(Id) ON DELETE CASCADE,
    FOREIGN KEY (AssignedBy) REFERENCES Users(Id)
);

-- 4. Departments Table (Dynamic)
CREATE TABLE Departments (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE,
    Code NVARCHAR(20) NOT NULL UNIQUE,
    Description NVARCHAR(255),
    ApproverUserId NVARCHAR(450),
    IsActive BIT NOT NULL DEFAULT 1,
    IsRequired BIT NOT NULL DEFAULT 1, -- Whether approval from this dept is mandatory
    SortOrder INT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    FOREIGN KEY (ApproverUserId) REFERENCES Users(Id)
);

-- 5. No Dues Requests Table
CREATE TABLE NoDuesRequests (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RequestNumber NVARCHAR(50) NOT NULL UNIQUE,
    EmployeeId NVARCHAR(450) NOT NULL,
    RequestDate DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    LastWorkingDate DATE,
    Reason NVARCHAR(500),
    Status NVARCHAR(20) NOT NULL DEFAULT 'Pending', -- Pending, InProgress, Approved, Rejected, Cancelled
    OverallRemarks NVARCHAR(1000),
    CompletedAt DATETIME2 NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    FOREIGN KEY (EmployeeId) REFERENCES Users(Id)
);

-- 6. No Dues Approvals Table (Dynamic per Department)
CREATE TABLE NoDuesApprovals (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RequestId INT NOT NULL,
    DepartmentId INT NOT NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Pending', -- Pending, Approved, Rejected
    ApprovedBy NVARCHAR(450) NULL,
    ApprovedAt DATETIME2 NULL,
    Remarks NVARCHAR(500),
    IsRequired BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    FOREIGN KEY (RequestId) REFERENCES NoDuesRequests(Id) ON DELETE CASCADE,
    FOREIGN KEY (DepartmentId) REFERENCES Departments(Id),
    FOREIGN KEY (ApprovedBy) REFERENCES Users(Id),
    UNIQUE(RequestId, DepartmentId)
);

-- 7. Audit Trail Table
CREATE TABLE AuditTrail (
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,
    EntityName NVARCHAR(100) NOT NULL,
    EntityId NVARCHAR(50) NOT NULL,
    Action NVARCHAR(50) NOT NULL, -- Created, Updated, Deleted, Approved, Rejected
    OldValues NVARCHAR(MAX),
    NewValues NVARCHAR(MAX),
    UserId NVARCHAR(450),
    Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    IPAddress NVARCHAR(45),
    UserAgent NVARCHAR(500),
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);

-- 8. Notifications Table
CREATE TABLE Notifications (
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId NVARCHAR(450) NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Message NVARCHAR(1000) NOT NULL,
    Type NVARCHAR(20) NOT NULL DEFAULT 'Info', -- Info, Success, Warning, Error
    IsRead BIT NOT NULL DEFAULT 0,
    RelatedEntityType NVARCHAR(50),
    RelatedEntityId NVARCHAR(50),
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ReadAt DATETIME2 NULL,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

-- 9. Email Queue Table
CREATE TABLE EmailQueue (
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,
    ToEmail NVARCHAR(256) NOT NULL,
    CcEmail NVARCHAR(500),
    BccEmail NVARCHAR(500),
    Subject NVARCHAR(200) NOT NULL,
    Body NVARCHAR(MAX) NOT NULL,
    IsHtml BIT NOT NULL DEFAULT 1,
    Priority INT NOT NULL DEFAULT 1, -- 1=High, 2=Normal, 3=Low
    Status NVARCHAR(20) NOT NULL DEFAULT 'Pending', -- Pending, Sent, Failed
    AttemptCount INT NOT NULL DEFAULT 0,
    MaxAttempts INT NOT NULL DEFAULT 3,
    ErrorMessage NVARCHAR(1000),
    ScheduledAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    SentAt DATETIME2 NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

-- 10. System Settings Table
CREATE TABLE SystemSettings (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    SettingKey NVARCHAR(100) NOT NULL UNIQUE,
    SettingValue NVARCHAR(1000),
    Description NVARCHAR(255),
    DataType NVARCHAR(20) NOT NULL DEFAULT 'String', -- String, Integer, Boolean, DateTime
    IsEditable BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

-- Create Indexes for Performance
CREATE INDEX IX_NoDuesRequests_EmployeeId ON NoDuesRequests(EmployeeId);
CREATE INDEX IX_NoDuesRequests_Status ON NoDuesRequests(Status);
CREATE INDEX IX_NoDuesRequests_RequestDate ON NoDuesRequests(RequestDate);

CREATE INDEX IX_NoDuesApprovals_RequestId ON NoDuesApprovals(RequestId);
CREATE INDEX IX_NoDuesApprovals_DepartmentId ON NoDuesApprovals(DepartmentId);
CREATE INDEX IX_NoDuesApprovals_Status ON NoDuesApprovals(Status);
CREATE INDEX IX_NoDuesApprovals_ApprovedBy ON NoDuesApprovals(ApprovedBy);

CREATE INDEX IX_AuditTrail_EntityName_EntityId ON AuditTrail(EntityName, EntityId);
CREATE INDEX IX_AuditTrail_UserId ON AuditTrail(UserId);
CREATE INDEX IX_AuditTrail_Timestamp ON AuditTrail(Timestamp);

CREATE INDEX IX_Notifications_UserId_IsRead ON Notifications(UserId, IsRead);
CREATE INDEX IX_EmailQueue_Status ON EmailQueue(Status);

-- Add Check Constraints
ALTER TABLE NoDuesRequests ADD CONSTRAINT CK_NoDuesRequests_Status 
    CHECK (Status IN ('Pending', 'InProgress', 'Approved', 'Rejected', 'Cancelled'));

ALTER TABLE NoDuesApprovals ADD CONSTRAINT CK_NoDuesApprovals_Status 
    CHECK (Status IN ('Pending', 'Approved', 'Rejected'));

ALTER TABLE Notifications ADD CONSTRAINT CK_Notifications_Type 
    CHECK (Type IN ('Info', 'Success', 'Warning', 'Error'));

ALTER TABLE EmailQueue ADD CONSTRAINT CK_EmailQueue_Status 
    CHECK (Status IN ('Pending', 'Sent', 'Failed'));

ALTER TABLE EmailQueue ADD CONSTRAINT CK_EmailQueue_Priority 
    CHECK (Priority BETWEEN 1 AND 3);

PRINT 'Database schema created successfully!';
