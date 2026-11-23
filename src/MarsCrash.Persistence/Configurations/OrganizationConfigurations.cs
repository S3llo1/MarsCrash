using MarsCrash.Domain.Organization;
using MarsCrash.Persistence.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarsCrash.Persistence.Configurations;

public sealed class ProvinceConfiguration : IEntityTypeConfiguration<Province>
{
    public void Configure(EntityTypeBuilder<Province> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(5).IsRequired();
        b.Property(x => x.Name).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class DistrictConfiguration : IEntityTypeConfiguration<District>
{
    public void Configure(EntityTypeBuilder<District> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.HasOne(x => x.Province).WithMany(p => p.Districts).HasForeignKey(x => x.ProvinceId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuthorityOfficeConfiguration : IEntityTypeConfiguration<AuthorityOffice>
{
    public void Configure(EntityTypeBuilder<AuthorityOffice> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.StationCode).HasMaxLength(30).IsRequired();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.StationCode).IsUnique();
        b.HasOne(x => x.District).WithMany(d => d.Offices).HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class UserOfficeAssignmentConfiguration : IEntityTypeConfiguration<UserOfficeAssignment>
{
    public void Configure(EntityTypeBuilder<UserOfficeAssignment> b)
    {
        b.HasKey(x => x.Id);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class LookupCodeConfiguration : IEntityTypeConfiguration<LookupCode>
{
    public void Configure(EntityTypeBuilder<LookupCode> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Category).HasMaxLength(60).IsRequired();
        b.Property(x => x.Code).HasMaxLength(30).IsRequired();
        b.Property(x => x.Label).HasMaxLength(200).IsRequired();
        b.HasIndex(x => new { x.Category, x.Code }).IsUnique();
    }
}

public sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasMaxLength(80);
        b.Property(x => x.Value).HasMaxLength(200).IsRequired();
    }
}