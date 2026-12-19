namespace Pharmacy.Domain;

/// <summary>Состояние брони в аптеке.</summary>
public enum ReservationStatus
{
    Pending,
    Confirmed,
    Cancelled,
    Completed
}
