namespace Pharmacy.Web.Models;

/// <summary>Состояние доступного остатка товара в кабинете.</summary>
public enum StaffStockStatus
{
    OutOfStock,
    Low,
    Available,
    Inactive
}
