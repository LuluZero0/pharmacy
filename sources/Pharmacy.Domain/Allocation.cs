namespace Pharmacy.Domain;

/// <summary>Связь брони с количеством упаковок конкретной партии.</summary>
public sealed class Allocation
{
    private Allocation() { }

    /// <summary>Фиксирует выделение упаковок из партии.</summary>
    public Allocation(int reservationId, int batchId, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(reservationId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        this.ReservationId = reservationId;
        this.BatchId = batchId;
        this.Quantity = quantity;
    }

    public int Id { get; private set; }
    public int ReservationId { get; private set; }
    public int BatchId { get; private set; }
    public int Quantity { get; private set; }
}
