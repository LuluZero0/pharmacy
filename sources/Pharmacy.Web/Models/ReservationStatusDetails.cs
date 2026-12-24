namespace Pharmacy.Web.Models;

using Pharmacy.Domain;

/// <summary>Сведения о брони без контактных данных посетителя.</summary>
public sealed record ReservationStatusDetails(int Number, string ProductName, int Quantity,
    long UnitPriceKopecks, DateTimeOffset CreatedAtUtc, ReservationStatus Status);
