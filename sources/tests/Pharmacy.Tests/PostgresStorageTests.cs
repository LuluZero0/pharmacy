namespace Pharmacy.Tests;

using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Pharmacy.Domain;
using Pharmacy.Infrastructure;

[TestFixture]
public sealed class PostgresStorageTests
{
    [Test, Category("PostgreSQL")]
    public async Task CreateAsync_PostgresDatabase_PersistsAllocation()
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__PostgresTest");
        if (string.IsNullOrWhiteSpace(connection))
        {
            Assert.Ignore("Не задана строка подключения к отдельной тестовой базе PostgreSQL.");
        }

        var options = new DbContextOptionsBuilder<PharmacyDbContext>().UseNpgsql(connection).Options;
        await using var db = new PharmacyDbContext(options);
        await db.Database.MigrateAsync();
        var product = new Product($"Тест {Guid.NewGuid():N}", "Уход", "Упаковка", 12500, "");
        db.Products.Add(product);
        await db.SaveChangesAsync();
        db.Batches.Add(new StockBatch(product.Id, "TEST", DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30), 5));
        await db.SaveChangesAsync();
        var service = new ReservationService(db, TimeProvider.System);

        var id = await service.CreateAsync(product.Id, 2, "Тест", "+79990000000");
        await service.ConfirmAsync(id);

        Assert.That(await db.Allocations.CountAsync(item => item.ReservationId == id), Is.EqualTo(1));
        Assert.That((await db.Batches.SingleAsync(item => item.ProductId == product.Id)).Reserved, Is.EqualTo(2));
    }
}
