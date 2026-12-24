namespace Pharmacy.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Pharmacy.Domain;

/// <summary>Изменяет остаток партии вместе с записью в журнале.</summary>
public sealed class StockAdjustmentService(PharmacyDbContext db, TimeProvider clock)
{
    private readonly PharmacyDbContext db = db;
    private readonly TimeProvider clock = clock;

    /// <summary>Проверяет версию партии и сохраняет изменение и запись журнала.</summary>
    public async Task AdjustAsync(int batchId, int quantity, long expectedVersion, string reason,
        string employeeId, CancellationToken cancellationToken = default)
    {
        var batch = await this.db.Batches.SingleOrDefaultAsync(item => item.Id == batchId, cancellationToken)
            ?? throw new InvalidOperationException("Партия не найдена.");
        if (batch.Version != expectedVersion)
        {
            throw new DbUpdateConcurrencyException("Партия изменилась.");
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length is < 5 or > 300)
        {
            throw new InvalidOperationException("Укажите причину от 5 до 300 символов.");
        }

        var previousQuantity = batch.Quantity;
        batch.AdjustQuantity(quantity);
        var record = new StockAdjustment(batch.Id, previousQuantity, quantity, reason, employeeId, this.clock.GetUtcNow());
        this.db.StockAdjustments.Add(record);
        await this.db.SaveChangesAsync(cancellationToken);
    }
}
