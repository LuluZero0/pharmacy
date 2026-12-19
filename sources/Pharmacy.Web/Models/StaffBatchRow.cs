namespace Pharmacy.Web.Models;

using Pharmacy.Domain;

/// <summary>Строка партии в кабинете сотрудника.</summary>
public sealed record StaffBatchRow(StockBatch Batch, string ProductName, BatchExpiryStatus ExpiryStatus);
