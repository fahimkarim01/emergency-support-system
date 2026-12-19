using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EmergencySupport.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, AppRole, int>(options)
{
    public DbSet<ResponderProfile> ResponderProfiles => Set<ResponderProfile>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentEvent> IncidentEvents => Set<IncidentEvent>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Feedback> Feedback => Set<Feedback>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public const string ActiveAssignmentFilter = "[Status] IN ('Offered','Accepted','EnRoute','OnScene')";

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {

        configurationBuilder.Properties<DateTime>().HaveConversion<UtcConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        var sqlite = Database.IsSqlite();

        b.Entity<AppUser>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            e.Property(x => x.Address).HasMaxLength(300);
        });

        b.Entity<ResponderProfile>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithOne(u => u.ResponderProfile)
                .HasForeignKey<ResponderProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Unit).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Availability).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<Incident>(e =>
        {
            e.Property(x => x.ReferenceCode).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.ReferenceCode).IsUnique();
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.AddressText).HasMaxLength(300);
            e.Property(x => x.Division).HasMaxLength(40);
            e.Property(x => x.District).HasMaxLength(40);
            e.Property(x => x.ContactPhone).HasMaxLength(30).IsRequired();
            e.HasIndex(x => new { x.Status, x.Priority, x.CreatedAtUtc });
            e.HasIndex(x => x.ReporterId);
            e.HasOne(x => x.Reporter).WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.Restrict);
            RowVersion(e.Property(x => x.RowVersion), sqlite);
        });

        b.Entity<IncidentEvent>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.IncidentId, x.AtUtc });
            e.HasOne(x => x.Incident).WithMany(i => i.Events).HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Assignment>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Incident).WithMany(i => i.Assignments).HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Responder).WithMany().HasForeignKey(x => x.ResponderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssignedBy).WithMany().HasForeignKey(x => x.AssignedById).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => x.ResponderId).IsUnique().HasFilter(ActiveAssignmentFilter).HasDatabaseName("UX_Assignments_ActivePerResponder");
            e.HasIndex(x => x.IncidentId).IsUnique().HasFilter(ActiveAssignmentFilter).HasDatabaseName("UX_Assignments_ActivePerIncident");
            RowVersion(e.Property(x => x.RowVersion), sqlite);
        });

        b.Entity<Notification>(e =>
        {
            e.Property(x => x.Message).HasMaxLength(400).IsRequired();
            e.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAtUtc });
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Incident).WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Feedback>(e =>
        {
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.HasIndex(x => x.IncidentId).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_Feedback_Rating", "[Rating] BETWEEN 1 AND 5"));
            e.HasOne(x => x.Incident).WithOne(i => i.Feedback).HasForeignKey<Feedback>(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Reporter).WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AuditLog>(e =>
        {
            e.Property(x => x.Action).HasMaxLength(80).IsRequired();
            e.Property(x => x.Details).HasMaxLength(500);
            e.HasIndex(x => x.AtUtc);
            e.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void RowVersion(Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder<byte[]> p, bool sqlite)
    {

        if (sqlite) p.IsRequired(false);
        else p.IsRowVersion();
    }

    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private sealed class NullableUtcConverter() : ValueConverter<DateTime?, DateTime?>(
        v => v.HasValue && v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : v,
        v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
}
