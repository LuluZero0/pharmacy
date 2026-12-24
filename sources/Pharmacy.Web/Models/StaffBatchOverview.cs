namespace Pharmacy.Web.Models;

using Pharmacy.Domain;

/// <summary>Партии и количество записей с истёкшим или близким сроком.</summary>
public sealed record StaffBatchOverview(IReadOnlyList<StaffBatchRow> Rows, BatchExpiryStatus? Status,
    int TotalCount, int ExpiredCount, int ExpiringSoonCount);
