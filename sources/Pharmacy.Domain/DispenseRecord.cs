namespace Pharmacy.Domain;

/// <summary>Запись журнала выдачи с ценой на момент бронирования.</summary>
public sealed class DispenseRecord
{
    private DispenseRecord() { }

    /// <summary>Регистрирует выдачу подтверждённой брони.</summary>
    public DispenseRecord(int reservationId, long totalKopecks, DateTimeOffset dispensedAtUtc, string employeeId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(reservationId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(totalKopecks);
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeId);
        this.ReservationId = reservationId;
        this.TotalKopecks = totalKopecks;
        this.DispensedAtUtc = dispensedAtUtc.ToUniversalTime();
        this.EmployeeId = employeeId;
    }

    public int Id { get; private set; }
    public int ReservationId { get; private set; }
    public long TotalKopecks { get; private set; }
    public DateTimeOffset DispensedAtUtc { get; private set; }
    public string EmployeeId { get; private set; } = string.Empty;
}
