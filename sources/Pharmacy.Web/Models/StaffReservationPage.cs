namespace Pharmacy.Web.Models;

using Pharmacy.Domain;

/// <summary>Страница броней и выбранные условия поиска.</summary>
public sealed record StaffReservationPage(IReadOnlyList<StaffReservationRow> Rows, string? Search,
    ReservationStatus? Status, int Page, int PageCount, int TotalCount);
