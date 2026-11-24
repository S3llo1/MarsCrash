using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MarsCrash.Persistence;

public sealed class MarsCrashDbContextFactory : IDesignTimeDbContextFactory<MarsCrashDbContext>
{
    public MarsCrashDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<MarsCrashDbContext>();
        builder.UseSqlServer(
            "Server=.;Database=MarsCrashDb;Trusted_Connection=True;TrustServerCertificate=True;");
        return new MarsCrashDbContext(builder.Options);
    }
}