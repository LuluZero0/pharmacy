namespace Pharmacy.Web.Models;

using Pharmacy.Domain;

/// <summary>Данные карточки каталога с доступным остатком.</summary>
public sealed record CatalogItem(Product Product, long Available);
