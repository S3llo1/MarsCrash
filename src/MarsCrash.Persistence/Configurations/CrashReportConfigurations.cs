using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Organization;
using MarsCrash.Persistence.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarsCrash.Persistence.Configurations;

public sealed class CrashReportConfiguration : IEntityTypeConfiguration<CrashReport>
{
    public void Configure(EntityTypeBuilder<CrashReport> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.MarsId).HasMaxLength(30).IsRequired();
        b.Property(x => x.PaperBookBarcode).HasMaxLength(40);
        b.Property(x => x.ReporterIdNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasIndex(x => x.MarsId).IsUnique();
        b.HasIndex(x => new { x.ProvinceId, x.DistrictId, x.OccurredAtStationId, x.Status });
        b.HasIndex(x => new { x.Status, x.ExpiresAtUtc });
        b.HasIndex(x => new { x.Status, x.SubmittedByUserId });
        b.Property(x => x.ReturnReason).HasMaxLength(1000);

        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Province>().WithMany().HasForeignKey(x => x.ProvinceId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<AuthorityOffice>().WithMany().HasForeignKey(x => x.OccurredAtStationId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<AuthorityOffice>().WithMany().HasForeignKey(x => x.ReportedAtOfficeId).OnDelete(DeleteBehavior.NoAction);

        b.HasMany(x => x.SectionProgress).WithOne().HasForeignKey(s => s.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Location).WithOne().HasForeignKey<CrashLocation>(l => l.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Environment).WithOne().HasForeignKey<CrashEnvironment>(e => e.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.OfficialReview).WithOne().HasForeignKey<CrashOfficialReview>(o => o.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Vehicles).WithOne().HasForeignKey(v => v.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Persons).WithOne().HasForeignKey(p => p.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.ContributoryFactors).WithOne().HasForeignKey(f => f.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Witnesses).WithOne().HasForeignKey(w => w.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Attachments).WithOne().HasForeignKey(a => a.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.ReviewNotes).WithOne().HasForeignKey(n => n.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SubmittedByUserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class CrashReportReviewNoteConfiguration : IEntityTypeConfiguration<CrashReportReviewNote>
{
    public void Configure(EntityTypeBuilder<CrashReportReviewNote> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Note).HasMaxLength(1000).IsRequired();
        b.HasIndex(x => new { x.CrashReportId, x.Round });
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewerUserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class CrashLocationConfiguration : IEntityTypeConfiguration<CrashLocation>
{
    public void Configure(EntityTypeBuilder<CrashLocation> b)
    {
        b.Property(x => x.GpsX).HasPrecision(11, 7);
        b.Property(x => x.GpsY).HasPrecision(11, 7);
    }
}

public sealed class CrashVehicleConfiguration : IEntityTypeConfiguration<CrashVehicle>
{
    public void Configure(EntityTypeBuilder<CrashVehicle> b)
    {
        b.HasMany(x => x.DamageZones).WithOne().HasForeignKey(d => d.CrashVehicleId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.DangerousGoods).WithOne().HasForeignKey<CrashDangerousGoods>(d => d.CrashVehicleId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CrashPersonConfiguration : IEntityTypeConfiguration<CrashPerson>
{
    public void Configure(EntityTypeBuilder<CrashPerson> b)
    {
        // NoAction avoids SQL Server multiple-cascade-paths cycle
        b.HasOne<CrashVehicle>().WithMany(v => v.Occupants).HasForeignKey(p => p.CrashVehicleId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.DriverLicence).WithOne().HasForeignKey<DriverLicenceInfo>(d => d.CrashPersonId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.PedestrianDetails).WithOne().HasForeignKey<PedestrianInfo>(p => p.CrashPersonId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CrashEnvironmentConfiguration : IEntityTypeConfiguration<CrashEnvironment>
{
    public void Configure(EntityTypeBuilder<CrashEnvironment> b)
    {
        b.HasMany(x => x.WeatherConditions).WithOne().HasForeignKey(w => w.CrashEnvironmentId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class StationTransferConfiguration : IEntityTypeConfiguration<StationTransfer>
{
    public void Configure(EntityTypeBuilder<StationTransfer> b)
    {
        b.HasOne<CrashReport>().WithMany().HasForeignKey(t => t.CrashReportId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<AuthorityOffice>().WithMany().HasForeignKey(t => t.FromOfficeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<AuthorityOffice>().WithMany().HasForeignKey(t => t.ToStationId).OnDelete(DeleteBehavior.NoAction);
    }
}