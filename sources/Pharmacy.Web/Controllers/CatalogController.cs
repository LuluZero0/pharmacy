namespace Pharmacy.Web.Controllers;

using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Infrastructure;
using Pharmacy.Web.Models;
using Pharmacy.Web.Services;

/// <summary>Публичный каталог и бронирование товаров.</summary>
public sealed class CatalogController(PharmacyDbContext db, ReservationService reservations, TimeProvider clock,
    ILogger<CatalogController> logger) : Controller
{
    private readonly PharmacyDbContext db = db;
    private readonly ReservationService reservations = reservations;
    private readonly TimeProvider clock = clock;
    private readonly ILogger<CatalogController> logger = logger;

    [HttpGet("/")]
    [HttpGet("/favorites")]
    public async Task<IActionResult> Index(string? q, string? category, string? sort,
        [FromQuery] CatalogFilters filters, CancellationToken cancellationToken)
    {
        if (!this.ModelState.IsValid)
        {
            filters = new CatalogFilters();
        }

        var favoritesOnly = this.Request.Path.StartsWithSegments("/favorites");
        var items = await this.LoadItemsAsync(cancellationToken, favoritesOnly);
        var categories = items.Select(item => item.Product.Category).Distinct().Order().ToArray();
        var total = items.Count;
        if (!string.IsNullOrWhiteSpace(q))
        {
            items = items.Where(item => item.Product.Name.Contains(q.Trim(), StringComparison.CurrentCultureIgnoreCase)
                || item.Product.Form.Contains(q.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            items = items.Where(item => item.Product.Category == category).ToList();
        }

        if (filters.MinPrice.HasValue)
        {
            items = items.Where(item => item.Product.PriceKopecks >= filters.MinPrice.Value * 100).ToList();
        }

        if (filters.MaxPrice.HasValue)
        {
            items = items.Where(item => item.Product.PriceKopecks <= filters.MaxPrice.Value * 100).ToList();
        }

        if (filters.MinAvailable.HasValue)
        {
            items = items.Where(item => item.Available >= filters.MinAvailable.Value).ToList();
        }

        items = sort switch
        {
            "price-asc" => items.OrderBy(item => item.Product.PriceKopecks).ToList(),
            "price-desc" => items.OrderByDescending(item => item.Product.PriceKopecks).ToList(),
            "name" => items.OrderBy(item => item.Product.Name).ToList(),
            _ => items.OrderBy(item => item.Product.Id).ToList()
        };
        return this.View(new CatalogViewModel(items, categories, q, category, sort, total, favoritesOnly, filters));
    }

    [HttpGet("/products/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var item = (await this.LoadItemsAsync(cancellationToken, true)).SingleOrDefault(entry => entry.Product.Id == id);
        return item is null ? this.NotFound() : this.View(new ProductViewModel(item, new ReservationForm()));
    }

    [HttpGet("/products/{id:int}/photo")]
    public async Task<IActionResult> Photo(int id, CancellationToken cancellationToken)
    {
        var data = await this.db.ProductImages.AsNoTracking()
            .Where(item => item.ProductId == id && item.Product.IsActive && item.Product.PhotoKey == ProductPhotos.Uploaded)
            .Select(item => item.Data).SingleOrDefaultAsync(cancellationToken);
        if (data is null)
        {
            return this.NotFound();
        }

        this.Response.Headers.CacheControl = "no-cache";
        return this.File(data, "image/webp");
    }

    [HttpPost("/products/{id:int}/reserve"), EnableRateLimiting("reservations")]
    public async Task<IActionResult> Reserve(int id, ReservationForm form, CancellationToken cancellationToken)
    {
        if (this.ModelState.IsValid)
        {
            try
            {
                var receipt = await this.reservations.CreateWithReceiptAsync(id, form.Quantity, form.Name, form.Phone, cancellationToken);
                this.TempData["ReceiptNumber"] = receipt.Number;
                this.TempData["ReceiptCode"] = receipt.TrackingCode;
                return this.RedirectToAction(nameof(Receipt), new { number = receipt.Number });
            }
            catch (InvalidOperationException exception)
            {
                this.ModelState.AddModelError(string.Empty, exception.Message);
            }
            catch (Exception exception) when (exception is DbUpdateException or DbException)
            {
                this.logger.LogWarning(exception, "Не удалось создать бронь для товара {ProductId}", id);
                this.ModelState.AddModelError(string.Empty, "Остаток изменился. Обновите страницу и повторите попытку.");
            }
        }

        var item = (await this.LoadItemsAsync(cancellationToken, true)).SingleOrDefault(entry => entry.Product.Id == id);
        return item is null ? this.NotFound() : this.View("Details", new ProductViewModel(item, form));
    }

    [HttpGet("/receipt/{number:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Receipt(int number)
    {
        if (number <= 0)
        {
            return this.NotFound();
        }

        var savedNumber = this.TempData["ReceiptNumber"] as int?;
        var code = this.TempData["ReceiptCode"] as string;
        return this.View(new ReceiptViewModel(number, savedNumber == number ? code : null));
    }

    private async Task<List<CatalogItem>> LoadItemsAsync(CancellationToken cancellationToken, bool includeUnavailable = false)
    {
        var today = DateOnly.FromDateTime(this.clock.GetUtcNow().UtcDateTime);
        var products = await this.db.Products.AsNoTracking().Where(item => item.IsActive).ToListAsync(cancellationToken);
        var batches = await this.db.Batches.AsNoTracking().Where(item => item.ExpiresOn >= today)
            .ToListAsync(cancellationToken);
        var available = batches.GroupBy(item => item.ProductId)
            .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Available));
        return products.Select(product => new CatalogItem(product, available.GetValueOrDefault(product.Id)))
            .Where(item => includeUnavailable || item.Available > 0).ToList();
    }
}
