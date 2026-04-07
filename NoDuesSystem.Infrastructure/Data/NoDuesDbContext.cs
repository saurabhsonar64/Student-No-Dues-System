using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NoDuesSystem.Core.Entities;
using NoDuesSystem.Core.Enums;

namespace NoDuesSystem.Infrastructure.Data;

public class NoDuesDbContext : IdentityDbContext<User, Role, string>
{
    public NoDuesDbContext(DbContextOptions<NoDuesDbContext> options) : base(options)
    {
    }

    // DbSets
    public DbSet<Department> Departments { get; set; }
    public DbSet<NoDuesRequest> NoDuesRequests { get; set; }
    public DbSet<NoDuesApproval> NoDuesApprovals { get; set; }
    public DbSet<AuditTrail> AuditTrails { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<EmailQueue> EmailQueue { get; set; }
    public DbSet<SystemSetting> SystemSettings { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Configure Identity tables
        builder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasIndex(e => e.EmployeeId).IsUnique();
            entity.Property(e => e.EmployeeId).HasMaxLength(50).IsRequired();
            entity.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.LastName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Department).HasMaxLength(100);
            entity.Property(e => e.Designation).HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        builder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        builder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AssignedAt).HasDefaultValueSql("GETUTCDATE()");
            
            entity.HasOne(e => e.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.AssignedByUser)
                .WithMany()
                .HasForeignKey(e => e.AssignedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure Department
        builder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasIndex(e => e.Code).IsUnique();
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Code).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(e => e.Approver)
                .WithMany(u => u.ManagedDepartments)
                .HasForeignKey(e => e.ApproverUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure NoDuesRequest
        builder.Entity<NoDuesRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.RequestNumber).IsUnique();
            entity.HasIndex(e => e.EmployeeId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.RequestDate);
            
            entity.Property(e => e.RequestNumber).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(500);
            entity.Property(e => e.OverallRemarks).HasMaxLength(1000);
            entity.Property(e => e.Status).HasConversion<string>();
            entity.Property(e => e.RequestDate).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(e => e.Employee)
                .WithMany(u => u.NoDuesRequests)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure NoDuesApproval
        builder.Entity<NoDuesApproval>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.RequestId);
            entity.HasIndex(e => e.DepartmentId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.ApprovedBy);
            entity.HasIndex(e => new { e.RequestId, e.DepartmentId }).IsUnique();

            entity.Property(e => e.Status).HasConversion<string>();
            entity.Property(e => e.Remarks).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(e => e.Request)
                .WithMany(r => r.Approvals)
                .HasForeignKey(e => e.RequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Department)
                .WithMany(d => d.NoDuesApprovals)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Approver)
                .WithMany(u => u.Approvals)
                .HasForeignKey(e => e.ApprovedBy)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure AuditTrail
        builder.Entity<AuditTrail>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.EntityName, e.EntityId });
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Timestamp);

            entity.Property(e => e.EntityName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.EntityId).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Action).HasMaxLength(50).IsRequired();
            entity.Property(e => e.IPAddress).HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.Timestamp).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(e => e.User)
                .WithMany(u => u.AuditTrails)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure Notification
        builder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.IsRead });

            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Message).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.Type).HasConversion<string>();
            entity.Property(e => e.RelatedEntityType).HasMaxLength(50);
            entity.Property(e => e.RelatedEntityId).HasMaxLength(50);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(e => e.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure EmailQueue
        builder.Entity<EmailQueue>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Status);

            entity.Property(e => e.ToEmail).HasMaxLength(256).IsRequired();
            entity.Property(e => e.CcEmail).HasMaxLength(500);
            entity.Property(e => e.BccEmail).HasMaxLength(500);
            entity.Property(e => e.Subject).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Priority).HasConversion<int>();
            entity.Property(e => e.Status).HasConversion<string>();
            entity.Property(e => e.ErrorMessage).HasMaxLength(1000);
            entity.Property(e => e.ScheduledAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        // Configure SystemSetting
        builder.Entity<SystemSetting>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.SettingKey).IsUnique();

            entity.Property(e => e.SettingKey).HasMaxLength(100).IsRequired();
            entity.Property(e => e.SettingValue).HasMaxLength(1000);
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.DataType).HasMaxLength(20).HasDefaultValue("String");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        // Seed initial data
        SeedData(builder);
    }

    private static void SeedData(ModelBuilder builder)
    {
        // Seed Roles
        builder.Entity<Role>().HasData(
            new Role { Id = "1", Name = "Admin", NormalizedName = "ADMIN", Description = "System Administrator" },
            new Role { Id = "2", Name = "Employee", NormalizedName = "EMPLOYEE", Description = "Regular Employee" },
            new Role { Id = "3", Name = "DepartmentApprover", NormalizedName = "DEPARTMENTAPPROVER", Description = "Department Approver" },
            new Role { Id = "4", Name = "HR", NormalizedName = "HR", Description = "Human Resources" },
            new Role { Id = "5", Name = "SuperAdmin", NormalizedName = "SUPERADMIN", Description = "Super Administrator" }
        );

        // Seed System Settings
        builder.Entity<SystemSetting>().HasData(
            new SystemSetting { Id = 1, SettingKey = "EmailEnabled", SettingValue = "true", Description = "Enable/Disable email notifications", DataType = "Boolean" },
            new SystemSetting { Id = 2, SettingKey = "MaxRequestsPerEmployee", SettingValue = "5", Description = "Maximum active requests per employee", DataType = "Integer" },
            new SystemSetting { Id = 3, SettingKey = "AutoApprovalDays", SettingValue = "7", Description = "Days after which pending requests are escalated", DataType = "Integer" },
            new SystemSetting { Id = 4, SettingKey = "CompanyName", SettingValue = "ABC Corporation", Description = "Company name for emails and reports", DataType = "String" },
            new SystemSetting { Id = 5, SettingKey = "RequestNumberPrefix", SettingValue = "ND", Description = "Prefix for request numbers", DataType = "String" }
        );
    }

    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.Entity is User || e.Entity is Department || e.Entity is NoDuesRequest || 
                       e.Entity is NoDuesApproval || e.Entity is SystemSetting)
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Property("CreatedAt") != null)
                    entry.Property("CreatedAt").CurrentValue = DateTime.UtcNow;
            }

            if (entry.Property("UpdatedAt") != null)
                entry.Property("UpdatedAt").CurrentValue = DateTime.UtcNow;
        }
    }
}
