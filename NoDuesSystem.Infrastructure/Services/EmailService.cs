using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using NoDuesSystem.Core.Entities;
using NoDuesSystem.Core.Enums;
using NoDuesSystem.Core.Interfaces;
using NoDuesSystem.Infrastructure.Data;

namespace NoDuesSystem.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly NoDuesDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        NoDuesDbContext context,
        IConfiguration configuration,
        ILogger<EmailService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true, string? ccEmail = null, string? bccEmail = null)
    {
        try
        {
            var emailSettings = GetEmailSettings();
            if (!emailSettings.IsEnabled) return false;

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(emailSettings.FromName, emailSettings.FromEmail));
            message.To.Add(new MailboxAddress("", toEmail));

            if (!string.IsNullOrEmpty(ccEmail))
            {
                message.Cc.Add(new MailboxAddress("", ccEmail));
            }

            if (!string.IsNullOrEmpty(bccEmail))
            {
                message.Bcc.Add(new MailboxAddress("", bccEmail));
            }

            message.Subject = subject;

            var bodyBuilder = new BodyBuilder();
            if (isHtml)
            {
                bodyBuilder.HtmlBody = body;
            }
            else
            {
                bodyBuilder.TextBody = body;
            }

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(emailSettings.SmtpServer, emailSettings.SmtpPort, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(emailSettings.Username, emailSettings.Password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {ToEmail}", toEmail);
            return false;
        }
    }

    public async Task<bool> QueueEmailAsync(string toEmail, string subject, string body, EmailPriority priority = EmailPriority.Normal, bool isHtml = true, string? ccEmail = null, string? bccEmail = null)
    {
        try
        {
            var emailQueue = new EmailQueue
            {
                ToEmail = toEmail,
                CcEmail = ccEmail,
                BccEmail = bccEmail,
                Subject = subject,
                Body = body,
                IsHtml = isHtml,
                Priority = priority,
                Status = EmailStatus.Pending,
                ScheduledAt = DateTime.UtcNow
            };

            _context.EmailQueue.Add(emailQueue);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to queue email to {ToEmail}", toEmail);
            return false;
        }
    }

    public async Task ProcessEmailQueueAsync()
    {
        var pendingEmails = await _context.EmailQueue
            .Where(e => e.Status == EmailStatus.Pending && e.ScheduledAt <= DateTime.UtcNow)
            .OrderBy(e => e.Priority)
            .ThenBy(e => e.CreatedAt)
            .Take(10) // Process 10 emails at a time
            .ToListAsync();

        foreach (var email in pendingEmails)
        {
            try
            {
                email.AttemptCount++;

                var success = await SendEmailAsync(
                    email.ToEmail,
                    email.Subject,
                    email.Body,
                    email.IsHtml,
                    email.CcEmail,
                    email.BccEmail
                );

                if (success)
                {
                    email.Status = EmailStatus.Sent;
                    email.SentAt = DateTime.UtcNow;
                    email.ErrorMessage = null;
                }
                else
                {
                    email.Status = email.AttemptCount >= email.MaxAttempts ? EmailStatus.Failed : EmailStatus.Pending;
                    email.ErrorMessage = "Failed to send email";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing email queue item {EmailId}", email.Id);
                email.Status = email.AttemptCount >= email.MaxAttempts ? EmailStatus.Failed : EmailStatus.Pending;
                email.ErrorMessage = ex.Message;
            }
        }

        if (pendingEmails.Any())
        {
            await _context.SaveChangesAsync();
        }
    }

    public async Task SendNoDuesRequestCreatedNotificationAsync(string employeeEmail, string requestNumber)
    {
        var companyName = await GetSystemSettingAsync("CompanyName", "ABC Corporation");
        
        var subject = $"No Dues Request Submitted - {requestNumber}";
        var body = $@"
            <html>
            <body>
                <h2>No Dues Request Submitted</h2>
                <p>Dear Employee,</p>
                <p>Your no dues request <strong>{requestNumber}</strong> has been successfully submitted.</p>
                <p>You will receive notifications as departments approve your request.</p>
                <p>You can track the status of your request in the No Dues System portal.</p>
                <br>
                <p>Best regards,<br>{companyName} HR Team</p>
            </body>
            </html>";

        await QueueEmailAsync(employeeEmail, subject, body, EmailPriority.Normal);
    }

    public async Task SendApprovalRequestNotificationAsync(string approverEmail, string employeeName, string requestNumber, string departmentName)
    {
        var companyName = await GetSystemSettingAsync("CompanyName", "ABC Corporation");
        
        var subject = $"Approval Required - No Dues Request {requestNumber}";
        var body = $@"
            <html>
            <body>
                <h2>Approval Required</h2>
                <p>Dear Approver,</p>
                <p>A no dues request requires your approval:</p>
                <ul>
                    <li><strong>Request Number:</strong> {requestNumber}</li>
                    <li><strong>Employee:</strong> {employeeName}</li>
                    <li><strong>Department:</strong> {departmentName}</li>
                </ul>
                <p>Please log in to the No Dues System to review and approve/reject this request.</p>
                <br>
                <p>Best regards,<br>{companyName} System</p>
            </body>
            </html>";

        await QueueEmailAsync(approverEmail, subject, body, EmailPriority.High);
    }

    public async Task SendApprovalStatusNotificationAsync(string employeeEmail, string requestNumber, string departmentName, string status, string? remarks = null)
    {
        var companyName = await GetSystemSettingAsync("CompanyName", "ABC Corporation");
        
        var subject = $"No Dues Request {status} - {requestNumber}";
        var body = $@"
            <html>
            <body>
                <h2>No Dues Request Update</h2>
                <p>Dear Employee,</p>
                <p>Your no dues request <strong>{requestNumber}</strong> has been <strong>{status.ToLower()}</strong> by {departmentName}.</p>";

        if (!string.IsNullOrEmpty(remarks))
        {
            body += $"<p><strong>Remarks:</strong> {remarks}</p>";
        }

        body += $@"
                <p>You can check the current status of your request in the No Dues System portal.</p>
                <br>
                <p>Best regards,<br>{companyName} HR Team</p>
            </body>
            </html>";

        await QueueEmailAsync(employeeEmail, subject, body, EmailPriority.Normal);
    }

    public async Task SendRequestCompletedNotificationAsync(string employeeEmail, string requestNumber, string finalStatus)
    {
        var companyName = await GetSystemSettingAsync("CompanyName", "ABC Corporation");
        
        var subject = $"No Dues Request {finalStatus} - {requestNumber}";
        var statusColor = finalStatus.ToLower() == "approved" ? "green" : "red";
        
        var body = $@"
            <html>
            <body>
                <h2>No Dues Request Completed</h2>
                <p>Dear Employee,</p>
                <p>Your no dues request <strong>{requestNumber}</strong> has been <strong style='color: {statusColor};'>{finalStatus.ToUpper()}</strong>.</p>";

        if (finalStatus.ToLower() == "approved")
        {
            body += "<p>All required departments have approved your request. You may proceed with your final formalities.</p>";
        }
        else
        {
            body += "<p>Your request has been rejected by one or more departments. Please contact HR for further assistance.</p>";
        }

        body += $@"
                <p>Thank you for using the No Dues System.</p>
                <br>
                <p>Best regards,<br>{companyName} HR Team</p>
            </body>
            </html>";

        await QueueEmailAsync(employeeEmail, subject, body, EmailPriority.High);
    }

    private EmailSettings GetEmailSettings()
    {
        return new EmailSettings
        {
            IsEnabled = _configuration.GetValue<bool>("EmailSettings:Enabled", false),
            SmtpServer = _configuration["EmailSettings:SmtpServer"] ?? "localhost",
            SmtpPort = _configuration.GetValue<int>("EmailSettings:SmtpPort", 587),
            Username = _configuration["EmailSettings:Username"] ?? "",
            Password = _configuration["EmailSettings:Password"] ?? "",
            FromEmail = _configuration["EmailSettings:FromEmail"] ?? "noreply@company.com",
            FromName = _configuration["EmailSettings:FromName"] ?? "No Dues System"
        };
    }

    private async Task<string> GetSystemSettingAsync(string key, string defaultValue)
    {
        var setting = await _context.SystemSettings
            .FirstOrDefaultAsync(s => s.SettingKey == key);

        return setting?.SettingValue ?? defaultValue;
    }

    private class EmailSettings
    {
        public bool IsEnabled { get; set; }
        public string SmtpServer { get; set; } = string.Empty;
        public int SmtpPort { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
    }
}
