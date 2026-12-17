namespace Pharmacy.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

/// <summary>Создаёт контекст PostgreSQL для команд миграции EF Core.</summary>
public sealed class PharmacyDbContextFactory : IDesignTimeDbContextFactory<PharmacyDbContext>
{
    public PharmacyDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Pharmacy")
            ?? "Host=localhost;Database=pharmacy;Username=postgres";
        var options = new DbContextOptionsBuilder<PharmacyDbContext>().UseNpgsql(connection).Options;
        return new PharmacyDbContext(options);
    }
}
