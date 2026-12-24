namespace Pharmacy.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Pharmacy.Domain;

/// <summary>Выполняет операции бронирования и выдачи в транзакциях.</summary>
public sealed class ReservationService(PharmacyDbContext db, TimeProvider clock)
{
    private readonly PharmacyDbContext db = db;
    private readonly TimeProvider clock = clock;

    private DateOnly Today => DateOnly.FromDateTime(this.clock.GetUtcNow().UtcDateTime);

    /// <summary>Удерживает годные упаковки по ближайшему сроку годности.</summary>
    public async Task<int> CreateAsync(int productId, int quantity, string name, string phone,
        CancellationToken cancellationToken = default)
    {
        var receipt = await this.CreateWithReceiptAsync(productId, quantity, name, phone, cancellationToken);
        return receipt.Number;
    }

    /// <summary>Создаёт бронь и возвращает данные для получения её статуса.</summary>
    public async Task<ReservationReceipt> CreateWithReceiptAsync(int productId, int quantity, string name, string phone,
        CancellationToken cancellationToken = default)
    {
        if (quantity is < 1 or > 20)
        {
            throw new InvalidOperationException("Можно забронировать от 1 до 20 упаковок.");
        }

        await using var transaction = await this.db.Database.BeginTransactionAsync(cancellationToken);
        var product = await this.db.Products.SingleOrDefaultAsync(
            item => item.Id == productId && item.IsActive, cancellationToken)
            ?? throw new InvalidOperationException("Товар не найден.");
        var today = this.Today;
        var batches = await this.db.Batches
            .Where(item => item.ProductId == productId && item.ExpiresOn >= today && item.Quantity > item.Reserved)
            .OrderBy(item => item.ExpiresOn).ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
        if (batches.Sum(item => (long)item.Available) < quantity)
        {
            throw new InvalidOperationException("Недостаточно товара в наличии.");
        }

        var reservation = new Reservation(productId, quantity, product.PriceKopecks, name, phone, this.clock.GetUtcNow());
        this.db.Reservations.Add(reservation);
        await this.db.SaveChangesAsync(cancellationToken);
        var remaining = quantity;
        foreach (var batch in batches)
        {
            if (remaining == 0)
            {
                break;
            }

            var take = Math.Min(remaining, batch.Available);
            batch.Reserve(take, today);
            this.db.Allocations.Add(new Allocation(reservation.Id, batch.Id, take));
            remaining -= take;
        }

        await this.db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ReservationReceipt(reservation.Id, reservation.TrackingCode!);
    }

    /// <summary>Подтверждает бронь, если выделенные партии ещё годны.</summary>
    public async Task ConfirmAsync(int id, CancellationToken cancellationToken = default)
    {
        await this.ChangeAsync(id, null, false, cancellationToken);
    }

    /// <summary>Отменяет бронь и освобождает удержанные упаковки.</summary>
    public async Task CancelAsync(int id, CancellationToken cancellationToken = default)
    {
        await this.ChangeAsync(id, null, true, cancellationToken);
    }

    /// <summary>Списывает упаковки и регистрирует выдачу сотрудником.</summary>
    public async Task CompleteAsync(int id, string employeeId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeId);
        await this.ChangeAsync(id, employeeId, false, cancellationToken);
    }

    private async Task ChangeAsync(int id, string? employeeId, bool cancel, CancellationToken cancellationToken)
    {
        await using var transaction = await this.db.Database.BeginTransactionAsync(cancellationToken);
        var reservation = await this.db.Reservations.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Бронь не найдена.");
        var allocations = await this.db.Allocations.Where(item => item.ReservationId == id)
            .ToListAsync(cancellationToken);
        var batchIds = allocations.Select(item => item.BatchId).ToArray();
        var batches = await this.db.Batches.Where(item => batchIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var today = this.Today;
        if (!cancel && batches.Values.Any(item => item.ExpiresOn < today))
        {
            throw new InvalidOperationException("Срок годности выделенной партии истёк. Отмените бронь.");
        }

        if (cancel)
        {
            reservation.Cancel();
            foreach (var allocation in allocations)
            {
                batches[allocation.BatchId].Release(allocation.Quantity);
            }
        }
        else if (employeeId is null)
        {
            reservation.Confirm();
        }
        else
        {
            reservation.Complete();
            foreach (var allocation in allocations)
            {
                batches[allocation.BatchId].Dispense(allocation.Quantity, today);
            }

            this.db.Dispenses.Add(new DispenseRecord(id, reservation.TotalKopecks, this.clock.GetUtcNow(), employeeId));
        }

        await this.db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
