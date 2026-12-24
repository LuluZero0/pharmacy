namespace Pharmacy.Web.Models;

/// <summary>Страница журнала корректировок.</summary>
public sealed record StockAdjustmentJournal(IReadOnlyList<StockAdjustmentJournalRow> Rows, int Page, int PageCount);
