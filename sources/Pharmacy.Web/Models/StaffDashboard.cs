namespace Pharmacy.Web.Models;

using Pharmacy.Domain;

/// <summary>Данные защищённого кабинета сотрудника.</summary>
public sealed record StaffDashboard(IReadOnlyList<StaffReservationRow> Reservations,
    IReadOnlyList<StaffBatchRow> Batches, IReadOnlyList<Product> Products);
