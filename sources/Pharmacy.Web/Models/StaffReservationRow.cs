namespace Pharmacy.Web.Models;

using Pharmacy.Domain;

/// <summary>Строка брони в кабинете сотрудника.</summary>
public sealed record StaffReservationRow(Reservation Reservation, string ProductName);
