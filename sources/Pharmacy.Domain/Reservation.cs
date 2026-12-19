namespace Pharmacy.Domain;

/// <summary>Бронь одного товара с зафиксированной ценой упаковки.</summary>
public sealed class Reservation
{
    private Reservation() { }

    /// <summary>Создаёт новую бронь с контактами для связи.</summary>
    public Reservation(int productId, int quantity, long unitPriceKopecks, string customerName,
        string phone, DateTimeOffset createdAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(productId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitPriceKopecks);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);
        this.ProductId = productId;
        this.Quantity = quantity;
        this.UnitPriceKopecks = unitPriceKopecks;
        this.CustomerName = customerName.Trim();
        this.Phone = phone.Trim();
        this.TrackingCode = ReservationTrackingCode.Create();
        this.CreatedAtUtc = createdAtUtc.ToUniversalTime();
        this.Status = ReservationStatus.Pending;
    }

    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public int Quantity { get; private set; }
    public long UnitPriceKopecks { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string? TrackingCode { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public ReservationStatus Status { get; private set; }
    public long Version { get; private set; }
    public long TotalKopecks => checked(this.UnitPriceKopecks * this.Quantity);

    /// <summary>Подтверждает новую бронь.</summary>
    public void Confirm()
    {
        if (this.Status != ReservationStatus.Pending)
        {
            throw new InvalidOperationException("Подтвердить можно только новую бронь.");
        }

        this.Status = ReservationStatus.Confirmed;
        this.Version++;
    }

    /// <summary>Отменяет новую или подтверждённую бронь.</summary>
    public void Cancel()
    {
        if (this.Status is not (ReservationStatus.Pending or ReservationStatus.Confirmed))
        {
            throw new InvalidOperationException("Эту бронь нельзя отменить.");
        }

        this.Status = ReservationStatus.Cancelled;
        this.Version++;
    }

    /// <summary>Отмечает выдачу подтверждённой брони.</summary>
    public void Complete()
    {
        if (this.Status != ReservationStatus.Confirmed)
        {
            throw new InvalidOperationException("Выдать можно только подтверждённую бронь.");
        }

        this.Status = ReservationStatus.Completed;
        this.Version++;
    }
}
