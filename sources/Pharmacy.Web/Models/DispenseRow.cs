namespace Pharmacy.Web.Models;

/// <summary>Строка журнала выдачи.</summary>
public sealed record DispenseRow(int ReservationId, string ProductName, long TotalKopecks,
    DateTimeOffset DispensedAtUtc, string Employee);
