namespace Pharmacy.Tests;

using NUnit.Framework;
using Pharmacy.Domain;

[TestFixture]
public sealed class StockBatchTests
{
    private static readonly DateOnly Today = new(2026, 12, 17);

    [Test]
    public void Reserve_ValidQuantity_UpdatesAvailability()
    {
        var batch = new StockBatch(1, "A1", Today, 5);
        batch.Reserve(3, Today);

        Assert.That(batch.Available, Is.EqualTo(2));
        Assert.That(batch.Reserved, Is.EqualTo(3));
    }

    [Test]
    public void Reserve_ExpiredBatch_Throws()
    {
        var batch = new StockBatch(1, "A1", Today.AddDays(-1), 5);

        Assert.That(() => batch.Reserve(1, Today), Throws.TypeOf<InvalidOperationException>());
    }

    [Test]
    public void Reserve_QuantityExceedsAvailable_Throws()
    {
        var batch = new StockBatch(1, "A1", Today, 2);

        Assert.That(() => batch.Reserve(3, Today), Throws.TypeOf<InvalidOperationException>());
    }

    [Test]
    public void Dispense_ReservedQuantity_ReducesStock()
    {
        var batch = new StockBatch(1, "A1", Today, 5);
        batch.Reserve(3, Today);
        batch.Dispense(3, Today);

        Assert.That(batch.Quantity, Is.EqualTo(2));
        Assert.That(batch.Reserved, Is.Zero);
    }
}
