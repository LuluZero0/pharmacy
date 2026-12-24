namespace Pharmacy.Infrastructure;

/// <summary>Номер и код, выданные при создании брони.</summary>
public sealed record ReservationReceipt(int Number, string TrackingCode);
