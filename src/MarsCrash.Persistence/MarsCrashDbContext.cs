using System.Reflection;
using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.Auditing;
using MarsCrash.Domain.Auth;
using MarsCrash.Domain.Common;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Organization;
using MarsCrash.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Persistence;

public sealed class MarsCrashDbContext(DbContextOptions<MarsCrashDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options), IUnitOfWork
{
    public DbSet<OtpVerification> OtpVerifications => Set<OtpVerification>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<AuthorityOffice> AuthorityOffices => Set<AuthorityOffice>();
    public DbSet<UserOfficeAssignment> UserOfficeAssignments => Set<UserOfficeAssignment>();
    public DbSet<LookupCode> LookupCodes => Set<LookupCode>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<CrashReport> CrashReports => Set<CrashReport>();
    public DbSet<CrashReportSectionProgress> SectionProgress => Set<CrashReportSectionProgress>();
    public DbSet<StationTransfer> StationTransfers => Set<StationTransfer>();
    public DbSet<CrashLocation> CrashLocations => Set<CrashLocation>();
    public DbSet<CrashVehicle> CrashVehicles => Set<CrashVehicle>();
    public DbSet<CrashVehicleDamage> CrashVehicleDamages => Set<CrashVehicleDamage>();
    public DbSet<CrashDangerousGoods> CrashDangerousGoods => Set<CrashDangerousGoods>();
    public DbSet<CrashPerson> CrashPersons => Set<CrashPerson>();
    public DbSet<DriverLicenceInfo> DriverLicences => Set<DriverLicenceInfo>();
    public DbSet<PedestrianInfo> PedestrianDetails => Set<PedestrianInfo>();
    public DbSet<CrashEnvironment> CrashEnvironments => Set<CrashEnvironment>();
   public DbSet<CrashWeatherCondition> CrashWeatherConditions => Set<CrashWeatherCondition>();
    public DbSet<CrashContributoryFactor> CrashContributoryFactors => Set<CrashContributoryFactor>();
    public DbSet<CrashWitness> CrashWitnesses => Set<CrashWitness>();
    public DbSet<CrashOfficialReview> CrashOfficialReviews => Set<CrashOfficialReview>();
    public DbSet<CrashReportAttachment> Attachments => Set<CrashReportAttachment>();
    public DbSet<CrashReportReviewNote> ReviewNotes => Set<CrashReportReviewNote>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasSequence<long>("MarsReportSeq", "dbo").StartsAt(1).IncrementsBy(1);
        builder.ApplyConfigurationsFromAssembly(typeof(MarsCrashDbContext).Assembly);

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                typeof(MarsCrashDbContext)
                    .GetMethod(nameof(ApplySoftDeleteFilter), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(null, [builder]);
            }
        }
    }

    private static void ApplySoftDeleteFilter<TEntity>(ModelBuilder builder) where TEntity : class, ISoftDeletable
        => builder.Entity<TEntity>().HasQueryFilter("SoftDeleteFilter", e => !e.IsDeleted);
}