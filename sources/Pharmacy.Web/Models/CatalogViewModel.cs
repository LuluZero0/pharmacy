namespace Pharmacy.Web.Models;

/// <summary>Каталог с выбранными фильтрами.</summary>
public sealed record CatalogViewModel(IReadOnlyList<CatalogItem> Items, IReadOnlyList<string> Categories,
    string? Query, string? Category, string? Sort, int ResultCount, bool FavoritesOnly, CatalogFilters Filters,
    int Page, int PageCount);
