namespace Pharmacy.Web.Models;

/// <summary>Строка журнала корректировок.</summary>
public sealed record StockAdjustmentJournalRow(int BatchId, string ProductName, string Series,
    int PreviousQuantity, int NewQuantity, string Reason, string EmployeeName, DateTimeOffset ChangedAtUtc);
