namespace Pharmacy.Tests;

using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Pharmacy.Domain;
using Pharmacy.Infrastructure;

[TestFixture]
public sealed class ReservationStorageTests
{
    private SqliteConnection connection = null!;
    private PharmacyDbContext db = null!;
    private TestClock clock = null!;
    private ReservationService service = null!;
    private int productId;

    [SetUp]
    public async Task SetUpAsync()
    {
        this.connection = new SqliteConnection("Data Source=:memory:");
        await this.connection.OpenAsync();
        var options = new DbContextOptionsBuilder<PharmacyDbContext>().UseSqlite(this.connection).Options;
        this.db = new PharmacyDbContext(options);
        await this.db.Database.EnsureCreatedAsync();
        this.clock = new TestClock();
        this.service = new ReservationService(this.db, this.clock);
        var product = new Product("Тестовый товар", "Тест", "Упаковка", 12500, "");
        this.db.Products.Add(product);
        this.db.Users.Add(new IdentityUser { Id = "employee", UserName = "employee" });
        await this.db.SaveChangesAsync();
        this.productId = product.Id;
        this.db.Batches.AddRange(
            new StockBatch(product.Id, "LATER", new DateOnly(2027, 3, 1), 5),
            new StockBatch(product.Id, "FIRST", new DateOnly(2027, 1, 2), 2),
            new StockBatch(product.Id, "EXPIRED", new DateOnly(2026, 12, 31), 10));
        await this.db.SaveChangesAsync();
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        await this.db.DisposeAsync();
        await this.connection.DisposeAsync();
    }

    [Test]
    public async Task CreateAsync_MultipleBatches_AllocatesEarliestFirst()
    {
        var id = await this.service.CreateAsync(this.productId, 3, "Тест", "+79990000000");
        this.db.ChangeTracker.Clear();
        var allocations = await this.db.Allocations.Where(item => item.ReservationId == id)
            .Join(this.db.Batches, item => item.BatchId, batch => batch.Id,
                (item, batch) => new { batch.Series, item.Quantity }).ToListAsync();

        Assert.That(allocations, Has.Count.EqualTo(2));
        Assert.That(allocations.Single(item => item.Series == "FIRST").Quantity, Is.EqualTo(2));
        Assert.That(allocations.Single(item => item.Series == "LATER").Quantity, Is.EqualTo(1));
    }

    [Test]
    public async Task CompleteAsync_ConfirmedReservation_WritesOneRecord()
    {
        var id = await this.service.CreateAsync(this.productId, 3, "Тест", "+79990000000");
        await this.service.ConfirmAsync(id);
        await this.service.CompleteAsync(id, "employee");

        Assert.That(await this.db.Dispenses.CountAsync(), Is.EqualTo(1));
        Assert.That((await this.db.Dispenses.SingleAsync()).TotalKopecks, Is.EqualTo(37500));
        Assert.That(await this.db.Batches.SumAsync(item => item.Reserved), Is.Zero);
        Assert.ThrowsAsync<InvalidOperationException>(async () => await this.service.CompleteAsync(id, "employee"));
        Assert.That(await this.db.Dispenses.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task CancelAsync_ConfirmedReservation_ReleasesStock()
    {
        var id = await this.service.CreateAsync(this.productId, 3, "Тест", "+79990000000");
        await this.service.ConfirmAsync(id);
        await this.service.CancelAsync(id);

        Assert.That(await this.db.Batches.SumAsync(item => item.Reserved), Is.Zero);
        Assert.That((await this.db.Reservations.SingleAsync()).Status, Is.EqualTo(ReservationStatus.Cancelled));
    }

    [Test]
    public async Task CompleteAsync_ExpiredAllocation_LeavesStockAndJournalUnchanged()
    {
        var id = await this.service.CreateAsync(this.productId, 2, "Тест", "+79990000000");
        await this.service.ConfirmAsync(id);
        this.clock.AdvanceDays(2);

        Assert.ThrowsAsync<InvalidOperationException>(async () => await this.service.CompleteAsync(id, "employee"));
        Assert.That(await this.db.Dispenses.CountAsync(), Is.Zero);
        Assert.That((await this.db.Reservations.SingleAsync()).Status, Is.EqualTo(ReservationStatus.Confirmed));
        Assert.That(await this.db.Batches.SumAsync(item => item.Reserved), Is.EqualTo(2));
    }

    [Test]
    public async Task CreateAsync_InsufficientStock_DoesNotCreateReservation()
    {
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await this.service.CreateAsync(this.productId, 8, "Тест", "+79990000000"));
        Assert.That(await this.db.Reservations.CountAsync(), Is.Zero);
    }

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => this.now;

        public void AdvanceDays(int days) => this.now = this.now.AddDays(days);
    }
}
