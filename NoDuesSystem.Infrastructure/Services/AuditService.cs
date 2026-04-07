using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NoDuesSystem.Core.Entities;
using NoDuesSystem.Infrastructure.Data;
using System.Text.Json;

namespace NoDuesSystem.Infrastructure.Services;

public interface IAuditService
{
    Task LogAsync(string entityName, string entityId, string action, object? oldValues = null, object? newValues = null, string? userId = null, string? ipAddress = null, string? userAgent = null);
    Task<List<AuditTrail>> GetAuditTrailAsync(string entityName, string entityId);
    Task<List<AuditTrail>> GetUserAuditTrailAsync(string userId, DateTime? fromDate = null, DateTime? toDate = null);
}

public class AuditService : IAuditService
{
    private readonly NoDuesDbContext _context;
    private readonly ILogger<AuditService> _logger;

    public AuditService(NoDuesDbContext context, ILogger<AuditService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogAsync(string entityName, string entityId, string action, object? oldValues = null, object? newValues = null, string? userId = null, string? ipAddress = null, string? userAgent = null)
    {
        try
        {
            var auditTrail = new AuditTrail
            {
                EntityName = entityName,
                EntityId = entityId,
                Action = action,
                OldValues = oldValues != null ? JsonSerializer.Serialize(oldValues) : null,
                NewValues = newValues != null ? JsonSerializer.Serialize(newValues) : null,
                UserId = userId,
                IPAddress = ipAddress,
                UserAgent = userAgent,
                Timestamp = DateTime.UtcNow
            };

            _context.AuditTrails.Add(auditTrail);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log audit trail for {EntityName} {EntityId}", entityName, entityId);
        }
    }

    public async Task<List<AuditTrail>> GetAuditTrailAsync(string entityName, string entityId)
    {
        return await _context.AuditTrails
            .Include(a => a.User)
            .Where(a => a.EntityName == entityName && a.EntityId == entityId)
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync();
    }

    public async Task<List<AuditTrail>> GetUserAuditTrailAsync(string userId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _context.AuditTrails
            .Include(a => a.User)
            .Where(a => a.UserId == userId);

        if (fromDate.HasValue)
        {
            query = query.Where(a => a.Timestamp >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(a => a.Timestamp <= toDate.Value);
        }

        return await query
            .OrderByDescending(a => a.Timestamp)
            .Take(100) // Limit to last 100 entries
            .ToListAsync();
    }
}
