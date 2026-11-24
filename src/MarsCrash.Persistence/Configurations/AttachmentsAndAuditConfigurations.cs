using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.Auditing;
using MarsCrash.Domain.CrashReports;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarsCrash.Persistence.Configurations;

public sealed class CrashReportAttachmentConfiguration : IEntityTypeConfiguration<CrashReportAttachment>
{
    public void Configure(EntityTypeBuilder<CrashReportAttachment> b)
    {
        b.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        b.Property(x => x.StorageBlobKey).HasMaxLength(500).IsRequired();
        b.Property(x => x.Sha256Hash).HasMaxLength(64).IsRequired();

        b.HasOne<CrashVehicle>().WithMany().HasForeignKey(a => a.CrashVehicleId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<CrashPerson>().WithMany().HasForeignKey(a => a.CrashPersonId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.Property(x => x.Action).HasMaxLength(80).IsRequired();
        b.HasIndex(x => new { x.CrashReportId, x.OccurredAtUtc });
    }
}