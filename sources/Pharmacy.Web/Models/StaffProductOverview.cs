namespace Pharmacy.Web.Models;

/// <summary>Товары и сводка доступных остатков.</summary>
public sealed record StaffProductOverview(IReadOnlyList<StaffProductRow> Rows, StaffStockStatus? Status,
    int TotalCount, int OutOfStockCount, int LowCount);
