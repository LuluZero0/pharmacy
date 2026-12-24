namespace Pharmacy.Web.Models;

/// <summary>Данные защищённого кабинета сотрудника.</summary>
public sealed record StaffDashboard(StaffReservationPage Reservations,
    StaffBatchOverview Batches, StaffProductOverview Products);
