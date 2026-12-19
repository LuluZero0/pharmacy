namespace Pharmacy.Web.Models;

using Pharmacy.Domain;

/// <summary>Товар и количество годных упаковок, свободных для бронирования.</summary>
public sealed record StaffProductRow(Product Product, long Available)
{
    public const int LowStockThreshold = 5;

    public StaffStockStatus StockStatus => !this.Product.IsActive ? StaffStockStatus.Inactive
        : this.Available == 0 ? StaffStockStatus.OutOfStock
        : this.Available <= LowStockThreshold ? StaffStockStatus.Low : StaffStockStatus.Available;
}
