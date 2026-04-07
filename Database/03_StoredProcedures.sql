-- Stored Procedures for No Dues Enhancement System
USE NoDuesSystemDB;
GO

-- 1. Create No Dues Request with Approvals
CREATE OR ALTER PROCEDURE sp_CreateNoDuesRequest
    @EmployeeId NVARCHAR(450),
    @LastWorkingDate DATE,
    @Reason NVARCHAR(500),
    @RequestId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Generate Request Number
        DECLARE @RequestNumber NVARCHAR(50);
        DECLARE @Counter INT;
        
        SELECT @Counter = ISNULL(MAX(CAST(SUBSTRING(RequestNumber, 3, LEN(RequestNumber)-2) AS INT)), 0) + 1
        FROM NoDuesRequests 
        WHERE RequestNumber LIKE 'ND%' AND ISNUMERIC(SUBSTRING(RequestNumber, 3, LEN(RequestNumber)-2)) = 1;
        
        SET @RequestNumber = 'ND' + FORMAT(@Counter, '000000');
        
        -- Insert Request
        INSERT INTO NoDuesRequests (RequestNumber, EmployeeId, LastWorkingDate, Reason, Status)
        VALUES (@RequestNumber, @EmployeeId, @LastWorkingDate, @Reason, 'Pending');
        
        SET @RequestId = SCOPE_IDENTITY();
        
        -- Create approval records for all active departments
        INSERT INTO NoDuesApprovals (RequestId, DepartmentId, Status, IsRequired)
        SELECT @RequestId, Id, 'Pending', IsRequired
        FROM Departments 
        WHERE IsActive = 1;
        
        -- Update request status to InProgress
        UPDATE NoDuesRequests 
        SET Status = 'InProgress', UpdatedAt = GETUTCDATE()
        WHERE Id = @RequestId;
        
        -- Insert audit trail
        INSERT INTO AuditTrail (EntityName, EntityId, Action, NewValues, UserId)
        VALUES ('NoDuesRequest', CAST(@RequestId AS NVARCHAR), 'Created', 
                '{"RequestNumber":"' + @RequestNumber + '","Status":"InProgress"}', @EmployeeId);
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 2. Update Approval Status
CREATE OR ALTER PROCEDURE sp_UpdateApprovalStatus
    @RequestId INT,
    @DepartmentId INT,
    @Status NVARCHAR(20),
    @ApprovedBy NVARCHAR(450),
    @Remarks NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Update approval status
        UPDATE NoDuesApprovals 
        SET Status = @Status,
            ApprovedBy = @ApprovedBy,
            ApprovedAt = CASE WHEN @Status IN ('Approved', 'Rejected') THEN GETUTCDATE() ELSE NULL END,
            Remarks = @Remarks,
            UpdatedAt = GETUTCDATE()
        WHERE RequestId = @RequestId AND DepartmentId = @DepartmentId;
        
        -- Check if all required approvals are complete
        DECLARE @PendingCount INT, @RejectedCount INT;
        
        SELECT 
            @PendingCount = SUM(CASE WHEN Status = 'Pending' AND IsRequired = 1 THEN 1 ELSE 0 END),
            @RejectedCount = SUM(CASE WHEN Status = 'Rejected' THEN 1 ELSE 0 END)
        FROM NoDuesApprovals 
        WHERE RequestId = @RequestId;
        
        -- Update overall request status
        DECLARE @NewStatus NVARCHAR(20);
        IF @RejectedCount > 0
            SET @NewStatus = 'Rejected';
        ELSE IF @PendingCount = 0
            SET @NewStatus = 'Approved';
        ELSE
            SET @NewStatus = 'InProgress';
        
        UPDATE NoDuesRequests 
        SET Status = @NewStatus,
            CompletedAt = CASE WHEN @NewStatus IN ('Approved', 'Rejected') THEN GETUTCDATE() ELSE NULL END,
            UpdatedAt = GETUTCDATE()
        WHERE Id = @RequestId;
        
        -- Insert audit trail
        INSERT INTO AuditTrail (EntityName, EntityId, Action, NewValues, UserId)
        VALUES ('NoDuesApproval', CAST(@RequestId AS NVARCHAR) + '-' + CAST(@DepartmentId AS NVARCHAR), 
                @Status, '{"Status":"' + @Status + '","Remarks":"' + ISNULL(@Remarks, '') + '"}', @ApprovedBy);
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 3. Get Request Details with Approvals
CREATE OR ALTER PROCEDURE sp_GetRequestDetails
    @RequestId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Request Details
    SELECT 
        r.Id,
        r.RequestNumber,
        r.EmployeeId,
        u.EmployeeId as EmployeeCode,
        u.FirstName + ' ' + u.LastName as EmployeeName,
        u.Email as EmployeeEmail,
        u.Department as EmployeeDepartment,
        u.Designation as EmployeeDesignation,
        r.RequestDate,
        r.LastWorkingDate,
        r.Reason,
        r.Status,
        r.OverallRemarks,
        r.CompletedAt,
        r.CreatedAt,
        r.UpdatedAt
    FROM NoDuesRequests r
    INNER JOIN Users u ON r.EmployeeId = u.Id
    WHERE r.Id = @RequestId;
    
    -- Approval Details
    SELECT 
        a.Id,
        a.RequestId,
        a.DepartmentId,
        d.Name as DepartmentName,
        d.Code as DepartmentCode,
        d.Description as DepartmentDescription,
        a.Status,
        a.ApprovedBy,
        approver.FirstName + ' ' + approver.LastName as ApproverName,
        a.ApprovedAt,
        a.Remarks,
        a.IsRequired,
        d.SortOrder,
        a.CreatedAt,
        a.UpdatedAt
    FROM NoDuesApprovals a
    INNER JOIN Departments d ON a.DepartmentId = d.Id
    LEFT JOIN Users approver ON a.ApprovedBy = approver.Id
    WHERE a.RequestId = @RequestId
    ORDER BY d.SortOrder;
END;
GO

-- 4. Get Pending Approvals for User
CREATE OR ALTER PROCEDURE sp_GetPendingApprovalsForUser
    @UserId NVARCHAR(450)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        r.Id as RequestId,
        r.RequestNumber,
        u.EmployeeId as EmployeeCode,
        u.FirstName + ' ' + u.LastName as EmployeeName,
        u.Department as EmployeeDepartment,
        r.RequestDate,
        r.LastWorkingDate,
        r.Reason,
        d.Name as DepartmentName,
        d.Code as DepartmentCode,
        a.Id as ApprovalId,
        a.Status,
        a.IsRequired,
        DATEDIFF(day, r.RequestDate, GETUTCDATE()) as DaysPending
    FROM NoDuesRequests r
    INNER JOIN Users u ON r.EmployeeId = u.Id
    INNER JOIN NoDuesApprovals a ON r.Id = a.RequestId
    INNER JOIN Departments d ON a.DepartmentId = d.Id
    WHERE d.ApproverUserId = @UserId 
        AND a.Status = 'Pending'
        AND r.Status = 'InProgress'
    ORDER BY r.RequestDate DESC;
END;
GO

-- 5. Get Employee Requests
CREATE OR ALTER PROCEDURE sp_GetEmployeeRequests
    @EmployeeId NVARCHAR(450),
    @Status NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        r.Id,
        r.RequestNumber,
        r.RequestDate,
        r.LastWorkingDate,
        r.Reason,
        r.Status,
        r.CompletedAt,
        COUNT(a.Id) as TotalDepartments,
        SUM(CASE WHEN a.Status = 'Approved' THEN 1 ELSE 0 END) as ApprovedCount,
        SUM(CASE WHEN a.Status = 'Rejected' THEN 1 ELSE 0 END) as RejectedCount,
        SUM(CASE WHEN a.Status = 'Pending' THEN 1 ELSE 0 END) as PendingCount,
        CAST(
            CASE 
                WHEN COUNT(a.Id) = 0 THEN 0
                WHEN COUNT(a.Id) = SUM(CASE WHEN a.Status = 'Approved' THEN 1 ELSE 0 END) THEN 100.0
                ELSE (SUM(CASE WHEN a.Status = 'Approved' THEN 1 ELSE 0 END) * 100.0) / COUNT(a.Id)
            END as DECIMAL(5,2)
        ) as CompletionPercentage
    FROM NoDuesRequests r
    LEFT JOIN NoDuesApprovals a ON r.Id = a.RequestId
    WHERE r.EmployeeId = @EmployeeId
        AND (@Status IS NULL OR r.Status = @Status)
    GROUP BY r.Id, r.RequestNumber, r.RequestDate, r.LastWorkingDate, 
             r.Reason, r.Status, r.CompletedAt
    ORDER BY r.RequestDate DESC;
END;
GO

-- 6. Dashboard Statistics
CREATE OR ALTER PROCEDURE sp_GetDashboardStats
    @UserId NVARCHAR(450) = NULL,
    @IsAdmin BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    
    IF @IsAdmin = 1
    BEGIN
        -- Admin Dashboard
        SELECT 
            'TotalRequests' as StatType,
            COUNT(*) as Value
        FROM NoDuesRequests
        
        UNION ALL
        
        SELECT 
            'PendingRequests' as StatType,
            COUNT(*) as Value
        FROM NoDuesRequests
        WHERE Status IN ('Pending', 'InProgress')
        
        UNION ALL
        
        SELECT 
            'ApprovedRequests' as StatType,
            COUNT(*) as Value
        FROM NoDuesRequests
        WHERE Status = 'Approved'
        
        UNION ALL
        
        SELECT 
            'RejectedRequests' as StatType,
            COUNT(*) as Value
        FROM NoDuesRequests
        WHERE Status = 'Rejected'
        
        UNION ALL
        
        SELECT 
            'ActiveEmployees' as StatType,
            COUNT(*) as Value
        FROM Users
        WHERE IsActive = 1;
    END
    ELSE
    BEGIN
        -- User Dashboard
        SELECT 
            'MyRequests' as StatType,
            COUNT(*) as Value
        FROM NoDuesRequests
        WHERE EmployeeId = @UserId
        
        UNION ALL
        
        SELECT 
            'PendingApprovals' as StatType,
            COUNT(*) as Value
        FROM NoDuesApprovals a
        INNER JOIN Departments d ON a.DepartmentId = d.Id
        INNER JOIN NoDuesRequests r ON a.RequestId = r.Id
        WHERE d.ApproverUserId = @UserId 
            AND a.Status = 'Pending'
            AND r.Status = 'InProgress';
    END
END;
GO

-- 7. Search Requests
CREATE OR ALTER PROCEDURE sp_SearchRequests
    @SearchTerm NVARCHAR(100) = NULL,
    @Status NVARCHAR(20) = NULL,
    @DepartmentId INT = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize;
    
    WITH SearchResults AS (
        SELECT 
            r.Id,
            r.RequestNumber,
            u.EmployeeId as EmployeeCode,
            u.FirstName + ' ' + u.LastName as EmployeeName,
            u.Department as EmployeeDepartment,
            r.RequestDate,
            r.LastWorkingDate,
            r.Status,
            r.Reason,
            COUNT(a.Id) as TotalDepartments,
            SUM(CASE WHEN a.Status = 'Approved' THEN 1 ELSE 0 END) as ApprovedCount,
            ROW_NUMBER() OVER (ORDER BY r.RequestDate DESC) as RowNum
        FROM NoDuesRequests r
        INNER JOIN Users u ON r.EmployeeId = u.Id
        LEFT JOIN NoDuesApprovals a ON r.Id = a.RequestId
        WHERE (@SearchTerm IS NULL OR 
               r.RequestNumber LIKE '%' + @SearchTerm + '%' OR
               u.FirstName LIKE '%' + @SearchTerm + '%' OR
               u.LastName LIKE '%' + @SearchTerm + '%' OR
               u.EmployeeId LIKE '%' + @SearchTerm + '%')
            AND (@Status IS NULL OR r.Status = @Status)
            AND (@FromDate IS NULL OR r.RequestDate >= @FromDate)
            AND (@ToDate IS NULL OR r.RequestDate <= @ToDate)
            AND (@DepartmentId IS NULL OR EXISTS (
                SELECT 1 FROM NoDuesApprovals a2 
                WHERE a2.RequestId = r.Id AND a2.DepartmentId = @DepartmentId
            ))
        GROUP BY r.Id, r.RequestNumber, u.EmployeeId, u.FirstName, u.LastName,
                 u.Department, r.RequestDate, r.LastWorkingDate, r.Status, r.Reason
    )
    SELECT *,
           (SELECT COUNT(*) FROM SearchResults) as TotalRecords
    FROM SearchResults
    WHERE RowNum > @Offset AND RowNum <= @Offset + @PageSize
    ORDER BY RequestDate DESC;
END;
GO

PRINT 'Stored procedures created successfully!';
