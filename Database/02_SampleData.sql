-- Sample Data for No Dues Enhancement System
USE NoDuesSystemDB;
GO

-- Insert Roles
INSERT INTO Roles (Name, Description) VALUES
('Admin', 'System Administrator with full access'),
('Employee', 'Regular employee who can submit no dues requests'),
('DepartmentApprover', 'Department head who can approve/reject requests'),
('HR', 'Human Resources personnel'),
('SuperAdmin', 'Super administrator with all privileges');

-- Insert System Settings
INSERT INTO SystemSettings (SettingKey, SettingValue, Description, DataType) VALUES
('EmailEnabled', 'true', 'Enable/Disable email notifications', 'Boolean'),
('MaxRequestsPerEmployee', '5', 'Maximum active requests per employee', 'Integer'),
('AutoApprovalDays', '7', 'Days after which pending requests are escalated', 'Integer'),
('SMTPServer', 'smtp.company.com', 'SMTP server for email notifications', 'String'),
('SMTPPort', '587', 'SMTP port number', 'Integer'),
('SMTPUsername', 'noreply@company.com', 'SMTP username', 'String'),
('SMTPPassword', '', 'SMTP password (encrypted)', 'String'),
('CompanyName', 'ABC Corporation', 'Company name for emails and reports', 'String'),
('RequestNumberPrefix', 'ND', 'Prefix for request numbers', 'String'),
('WorkflowEnabled', 'true', 'Enable workflow engine', 'Boolean');

-- Insert Sample Users (Note: In real implementation, these would be created through Identity)
INSERT INTO Users (Id, EmployeeId, FirstName, LastName, Email, Department, Designation, JoiningDate) VALUES
('user1-guid', 'EMP001', 'John', 'Doe', 'john.doe@company.com', 'IT', 'Software Developer', '2020-01-15'),
('user2-guid', 'EMP002', 'Jane', 'Smith', 'jane.smith@company.com', 'HR', 'HR Manager', '2019-03-20'),
('user3-guid', 'EMP003', 'Mike', 'Johnson', 'mike.johnson@company.com', 'Finance', 'Finance Manager', '2018-07-10'),
('user4-guid', 'EMP004', 'Sarah', 'Wilson', 'sarah.wilson@company.com', 'Admin', 'Admin Officer', '2021-02-28'),
('user5-guid', 'EMP005', 'David', 'Brown', 'david.brown@company.com', 'IT', 'IT Manager', '2017-11-05'),
('user6-guid', 'EMP006', 'Lisa', 'Davis', 'lisa.davis@company.com', 'Marketing', 'Marketing Executive', '2022-01-10'),
('admin-guid', 'ADMIN001', 'System', 'Admin', 'admin@company.com', 'IT', 'System Administrator', '2015-01-01');

-- Insert User Roles
INSERT INTO UserRoles (UserId, RoleId, AssignedBy) VALUES
('admin-guid', 1, 'admin-guid'), -- Admin role
('admin-guid', 5, 'admin-guid'), -- SuperAdmin role
('user1-guid', 2, 'admin-guid'), -- Employee role
('user2-guid', 3, 'admin-guid'), -- DepartmentApprover role
('user2-guid', 4, 'admin-guid'), -- HR role
('user3-guid', 3, 'admin-guid'), -- DepartmentApprover role
('user4-guid', 3, 'admin-guid'), -- DepartmentApprover role
('user5-guid', 3, 'admin-guid'), -- DepartmentApprover role
('user6-guid', 2, 'admin-guid'); -- Employee role

-- Insert Departments
INSERT INTO Departments (Name, Code, Description, ApproverUserId, IsRequired, SortOrder) VALUES
('Human Resources', 'HR', 'Employee records, policies, and final clearance', 'user2-guid', 1, 1),
('Information Technology', 'IT', 'IT assets, access cards, and system access', 'user5-guid', 1, 2),
('Finance & Accounts', 'FIN', 'Salary clearance, advances, and financial dues', 'user3-guid', 1, 3),
('Administration', 'ADM', 'Office assets, keys, and administrative clearance', 'user4-guid', 1, 4),
('Library', 'LIB', 'Books and library materials clearance', NULL, 0, 5),
('Security', 'SEC', 'ID cards and security clearance', NULL, 1, 6);

-- Insert Sample No Dues Request
INSERT INTO NoDuesRequests (RequestNumber, EmployeeId, LastWorkingDate, Reason, Status) VALUES
('ND2024001', 'user1-guid', '2024-04-30', 'Resignation - Better opportunity', 'InProgress'),
('ND2024002', 'user6-guid', '2024-05-15', 'Transfer to another location', 'Pending');

-- Insert No Dues Approvals for the requests
-- For Request 1 (user1-guid)
INSERT INTO NoDuesApprovals (RequestId, DepartmentId, Status, ApprovedBy, ApprovedAt, Remarks) VALUES
(1, 1, 'Approved', 'user2-guid', GETUTCDATE(), 'All HR formalities completed'),
(1, 2, 'Pending', NULL, NULL, NULL),
(1, 3, 'Pending', NULL, NULL, NULL),
(1, 4, 'Approved', 'user4-guid', GETUTCDATE(), 'Office keys and assets returned'),
(1, 5, 'Approved', NULL, GETUTCDATE(), 'No library dues'),
(1, 6, 'Pending', NULL, NULL, NULL);

-- For Request 2 (user6-guid)
INSERT INTO NoDuesApprovals (RequestId, DepartmentId, Status) VALUES
(2, 1, 'Pending'),
(2, 2, 'Pending'),
(2, 3, 'Pending'),
(2, 4, 'Pending'),
(2, 5, 'Pending'),
(2, 6, 'Pending');

-- Insert Sample Notifications
INSERT INTO Notifications (UserId, Title, Message, Type, RelatedEntityType, RelatedEntityId) VALUES
('user1-guid', 'No Dues Request Submitted', 'Your no dues request ND2024001 has been submitted successfully.', 'Success', 'NoDuesRequest', '1'),
('user2-guid', 'Approval Required', 'No dues request ND2024001 requires your approval.', 'Info', 'NoDuesRequest', '1'),
('user5-guid', 'Approval Required', 'No dues request ND2024001 requires your approval.', 'Info', 'NoDuesRequest', '1'),
('user6-guid', 'No Dues Request Submitted', 'Your no dues request ND2024002 has been submitted successfully.', 'Success', 'NoDuesRequest', '2');

-- Insert Sample Audit Trail
INSERT INTO AuditTrail (EntityName, EntityId, Action, NewValues, UserId, IPAddress) VALUES
('NoDuesRequest', '1', 'Created', '{"RequestNumber":"ND2024001","Status":"Pending"}', 'user1-guid', '192.168.1.100'),
('NoDuesApproval', '1', 'Approved', '{"Status":"Approved","Remarks":"All HR formalities completed"}', 'user2-guid', '192.168.1.101'),
('NoDuesApproval', '4', 'Approved', '{"Status":"Approved","Remarks":"Office keys and assets returned"}', 'user4-guid', '192.168.1.102'),
('NoDuesRequest', '2', 'Created', '{"RequestNumber":"ND2024002","Status":"Pending"}', 'user6-guid', '192.168.1.103');

PRINT 'Sample data inserted successfully!';

-- Create a view for easy reporting
GO
CREATE VIEW vw_NoDuesRequestStatus AS
SELECT 
    r.Id as RequestId,
    r.RequestNumber,
    u.EmployeeId,
    u.FirstName + ' ' + u.LastName as EmployeeName,
    u.Email as EmployeeEmail,
    u.Department as EmployeeDepartment,
    r.RequestDate,
    r.LastWorkingDate,
    r.Reason,
    r.Status as OverallStatus,
    COUNT(a.Id) as TotalDepartments,
    SUM(CASE WHEN a.Status = 'Approved' THEN 1 ELSE 0 END) as ApprovedCount,
    SUM(CASE WHEN a.Status = 'Rejected' THEN 1 ELSE 0 END) as RejectedCount,
    SUM(CASE WHEN a.Status = 'Pending' THEN 1 ELSE 0 END) as PendingCount,
    CAST(
        CASE 
            WHEN COUNT(a.Id) = SUM(CASE WHEN a.Status = 'Approved' THEN 1 ELSE 0 END) THEN 100.0
            ELSE (SUM(CASE WHEN a.Status = 'Approved' THEN 1 ELSE 0 END) * 100.0) / COUNT(a.Id)
        END as DECIMAL(5,2)
    ) as CompletionPercentage
FROM NoDuesRequests r
INNER JOIN Users u ON r.EmployeeId = u.Id
LEFT JOIN NoDuesApprovals a ON r.Id = a.RequestId
GROUP BY r.Id, r.RequestNumber, u.EmployeeId, u.FirstName, u.LastName, 
         u.Email, u.Department, r.RequestDate, r.LastWorkingDate, r.Reason, r.Status;

GO

-- Create a view for department-wise approval status
CREATE VIEW vw_DepartmentApprovalStatus AS
SELECT 
    r.Id as RequestId,
    r.RequestNumber,
    u.FirstName + ' ' + u.LastName as EmployeeName,
    d.Name as DepartmentName,
    d.Code as DepartmentCode,
    a.Status as ApprovalStatus,
    a.Remarks,
    a.ApprovedAt,
    approver.FirstName + ' ' + approver.LastName as ApproverName,
    d.SortOrder
FROM NoDuesRequests r
INNER JOIN Users u ON r.EmployeeId = u.Id
INNER JOIN NoDuesApprovals a ON r.Id = a.RequestId
INNER JOIN Departments d ON a.DepartmentId = d.Id
LEFT JOIN Users approver ON a.ApprovedBy = approver.Id;

PRINT 'Views created successfully!';
