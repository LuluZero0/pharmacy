namespace Pharmacy.Web.Models;

/// <summary>Карточка товара и форма бронирования.</summary>
public sealed record ProductViewModel(CatalogItem Item, ReservationForm Form, string ReturnUrl);
