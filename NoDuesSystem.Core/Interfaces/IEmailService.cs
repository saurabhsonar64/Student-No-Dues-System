using NoDuesSystem.Core.Enums;

namespace NoDuesSystem.Core.Interfaces;

public interface IEmailService
{
    Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true, string? ccEmail = null, string? bccEmail = null);
    Task<bool> QueueEmailAsync(string toEmail, string subject, string body, EmailPriority priority = EmailPriority.Normal, bool isHtml = true, string? ccEmail = null, string? bccEmail = null);
    Task ProcessEmailQueueAsync();
    Task SendNoDuesRequestCreatedNotificationAsync(string employeeEmail, string requestNumber);
    Task SendApprovalRequestNotificationAsync(string approverEmail, string employeeName, string requestNumber, string departmentName);
    Task SendApprovalStatusNotificationAsync(string employeeEmail, string requestNumber, string departmentName, string status, string? remarks = null);
    Task SendRequestCompletedNotificationAsync(string employeeEmail, string requestNumber, string finalStatus);
}
