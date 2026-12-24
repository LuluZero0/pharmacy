namespace Pharmacy.Web.Controllers;

using System.Data.Common;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Domain;
using Pharmacy.Infrastructure;
using Pharmacy.Web.Models;
using Pharmacy.Web.Services;

/// <summary>Защищённые операции сотрудника аптеки.</summary>
[Authorize(Roles = "Staff")]
[Route("staff")]
public sealed class StaffController(PharmacyDbContext db, ReservationService reservations,
    SignInManager<IdentityUser> signIn, TimeProvider clock, ILogger<StaffController> logger) : Controller
{
    private readonly PharmacyDbContext db = db;
    private readonly ReservationService reservations = reservations;
    private readonly SignInManager<IdentityUser> signIn = signIn;
    private readonly TimeProvider clock = clock;
    private readonly ILogger<StaffController> logger = logger;
    private const int ReservationsPerPage = 20;

    [AllowAnonymous, HttpGet("login")]
    public IActionResult Login()
    {
        return this.User.IsInRole("Staff") ? this.RedirectToAction(nameof(Index)) : this.View(new StaffLoginForm());
    }

    [AllowAnonymous, HttpPost("login"), EnableRateLimiting("staff-login")]
    public async Task<IActionResult> Login(StaffLoginForm form)
    {
        if (this.ModelState.IsValid)
        {
            var result = await this.signIn.PasswordSignInAsync(form.Username, form.Password, false, true);
            if (result.Succeeded)
            {
                return this.RedirectToAction(nameof(Index));
            }

            this.ModelState.AddModelError(string.Empty, "Неверный логин или пароль. При блокировке повторите позже.");
        }

        form.Password = string.Empty;
        return this.View(form);
    }

    [HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await this.signIn.SignOutAsync();
        return this.RedirectToAction(nameof(Login));
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, ReservationStatus? status, int page,
        BatchExpiryStatus? batchStatus, StaffStockStatus? stockStatus, CancellationToken cancellationToken)
    {
        search = NormalizeSearch(search);
        status = NormalizeStatus(status);
        batchStatus = NormalizeBatchStatus(batchStatus);
        stockStatus = NormalizeStockStatus(stockStatus);
        var query = this.db.Reservations.AsNoTracking();
        if (status.HasValue)
        {
            query = query.Where(item => item.Status == status.Value);
        }

        if (search is not null)
        {
            var productsForSearch = await this.db.Products.AsNoTracking()
                .Select(item => new { item.Id, item.Name }).ToListAsync(cancellationToken);
            var productIds = productsForSearch.Where(item => item.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
                .Select(item => item.Id).ToArray();
            var hasNumber = int.TryParse(search, out var number) && number > 0;
            query = query.Where(item => productIds.Contains(item.ProductId) || (hasNumber && item.Id == number));
        }

        var total = await query.CountAsync(cancellationToken);
        var pageCount = total == 0 ? 1 : (total - 1) / ReservationsPerPage + 1;
        page = Math.Clamp(page, 1, pageCount);
        var requests = await (from reservation in query
                              join product in this.db.Products.AsNoTracking() on reservation.ProductId equals product.Id
                              orderby reservation.Id descending
                              select new StaffReservationRow(reservation, product.Name))
            .Skip((page - 1) * ReservationsPerPage).Take(ReservationsPerPage).ToListAsync(cancellationToken);
        var reservationPage = new StaffReservationPage(requests, search, status, page, pageCount, total);
        var batches = await (from batch in this.db.Batches.AsNoTracking()
                             join product in this.db.Products.AsNoTracking() on batch.ProductId equals product.Id
                             select new { Batch = batch, ProductName = product.Name }).ToListAsync(cancellationToken);
        var today = this.Today;
        var batchRows = batches.Select(item => new StaffBatchRow(item.Batch, item.ProductName, item.Batch.GetExpiryStatus(today)))
            .OrderBy(item => item.ExpiryStatus).ThenBy(item => item.Batch.ExpiresOn).ThenBy(item => item.ProductName).ToArray();
        var batchOverview = new StaffBatchOverview(
            batchRows.Where(item => !batchStatus.HasValue || item.ExpiryStatus == batchStatus.Value).ToArray(),
            batchStatus, batchRows.Length, batchRows.Count(item => item.ExpiryStatus == BatchExpiryStatus.Expired),
            batchRows.Count(item => item.ExpiryStatus == BatchExpiryStatus.ExpiringSoon));
        var products = await this.db.Products.AsNoTracking().OrderBy(item => item.Name).ToListAsync(cancellationToken);
        var available = batchRows.Where(item => item.Batch.ExpiresOn >= today)
            .GroupBy(item => item.Batch.ProductId)
            .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Batch.Available));
        var productRows = products.Select(product => new StaffProductRow(product, available.GetValueOrDefault(product.Id))).ToArray();
        var productOverview = new StaffProductOverview(
            productRows.Where(item => !stockStatus.HasValue || item.StockStatus == stockStatus.Value).ToArray(),
            stockStatus, productRows.Length, productRows.Count(item => item.StockStatus == StaffStockStatus.OutOfStock),
            productRows.Count(item => item.StockStatus == StaffStockStatus.Low));
        return this.View(new StaffDashboard(reservationPage, batchOverview, productOverview));
    }

    [HttpGet("dispenses")]
    public async Task<IActionResult> Dispenses(CancellationToken cancellationToken)
    {
        var rows = await (from record in this.db.Dispenses.AsNoTracking()
                          join reservation in this.db.Reservations.AsNoTracking() on record.ReservationId equals reservation.Id
                          join product in this.db.Products.AsNoTracking() on reservation.ProductId equals product.Id
                          join user in this.db.Users.AsNoTracking() on record.EmployeeId equals user.Id
                          select new DispenseRow(record.ReservationId, product.Name, record.TotalKopecks,
                              record.DispensedAtUtc, user.UserName ?? "")).ToListAsync(cancellationToken);
        return this.View(rows.OrderByDescending(item => item.DispensedAtUtc).ToArray());
    }

    [HttpPost("reservations/{id:int}/{operation}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Change(int id, string operation, [FromQuery] string? search,
        [FromQuery] ReservationStatus? status, [FromQuery] int page, [FromQuery] BatchExpiryStatus? batchStatus,
        [FromQuery] StaffStockStatus? stockStatus, CancellationToken cancellationToken)
    {
        try
        {
            switch (operation)
            {
                case "confirm":
                    await this.reservations.ConfirmAsync(id, cancellationToken);
                    break;
                case "cancel":
                    await this.reservations.CancelAsync(id, cancellationToken);
                    break;
                case "complete":
                    var employeeId = this.User.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? throw new InvalidOperationException("Сеанс сотрудника истёк.");
                    await this.reservations.CompleteAsync(id, employeeId, cancellationToken);
                    break;
                default:
                    return this.NotFound();
            }

            this.TempData["Message"] = "Операция выполнена.";
        }
        catch (InvalidOperationException exception)
        {
            this.TempData["Error"] = exception.Message;
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException)
        {
            this.logger.LogWarning(exception, "Конфликт при обработке брони {ReservationId}", id);
            this.TempData["Error"] = "Данные изменились. Обновите страницу и повторите операцию.";
        }

        return this.RedirectToAction(nameof(Index), "Staff", new
        {
            search = NormalizeSearch(search),
            status = NormalizeStatus(status),
            page = Math.Max(page, 1),
            batchStatus = NormalizeBatchStatus(batchStatus),
            stockStatus = NormalizeStockStatus(stockStatus)
        }, "reservations");
    }

    [HttpGet("batches/new")]
    public async Task<IActionResult> NewBatch(int? productId, CancellationToken cancellationToken)
    {
        await this.LoadProductsAsync(cancellationToken);
        var selectedId = productId is > 0 && await this.db.Products.AnyAsync(
            item => item.Id == productId && item.IsActive, cancellationToken) ? productId.Value : 0;
        return this.View(new BatchForm { ProductId = selectedId, ExpiresOn = this.Today.AddMonths(6), Quantity = 10 });
    }

    [HttpPost("batches/new"), ValidateAntiForgeryToken]
    public async Task<IActionResult> NewBatch(BatchForm form, CancellationToken cancellationToken)
    {
        if (form.ExpiresOn < this.Today)
        {
            this.ModelState.AddModelError(nameof(form.ExpiresOn), "Срок годности уже истёк.");
        }

        if (!await this.db.Products.AnyAsync(item => item.Id == form.ProductId && item.IsActive, cancellationToken))
        {
            this.ModelState.AddModelError(nameof(form.ProductId), "Выберите существующий товар.");
        }

        if (this.ModelState.IsValid)
        {
            this.db.Batches.Add(new StockBatch(form.ProductId, form.Series, form.ExpiresOn, form.Quantity));
            try
            {
                await this.db.SaveChangesAsync(cancellationToken);
                this.TempData["Message"] = "Партия добавлена.";
                return this.RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                this.ModelState.AddModelError(nameof(form.Series), "Не удалось добавить серию. Проверьте, нет ли такой партии.");
            }
        }

        await this.LoadProductsAsync(cancellationToken);
        return this.View(form);
    }

    [HttpGet("products/new")]
    public IActionResult NewProduct()
    {
        return this.View(new ProductForm());
    }

    [HttpPost("products/new"), ValidateAntiForgeryToken]
    [RequestSizeLimit(ProductImageService.MaxUploadBytes + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = ProductImageService.MaxUploadBytes)]
    public async Task<IActionResult> NewProduct(ProductForm input, CancellationToken cancellationToken)
    {
        if (!new[] { "Лекарства", "Медтехника", "Витамины", "Перевязочные", "Уход" }.Contains(input.Category))
        {
            this.ModelState.AddModelError(nameof(input.Category), "Выберите категорию из списка.");
        }

        if (!string.IsNullOrEmpty(input.PhotoKey) && !ProductPhotos.Options.ContainsKey(input.PhotoKey))
        {
            this.ModelState.AddModelError(nameof(input.PhotoKey), "Выберите фотографию из списка.");
        }

        byte[]? photo = null;
        if (this.ModelState.IsValid && input.Photo is not null)
        {
            try
            {
                photo = await ProductImageService.PrepareAsync(input.Photo, cancellationToken);
            }
            catch (InvalidDataException exception)
            {
                this.ModelState.AddModelError(nameof(input.Photo), exception.Message);
            }
        }

        if (this.ModelState.IsValid)
        {
            var product = new Product(input.Name, input.Category, input.Form, ToKopecks(input.Price),
                input.Description, photo is null ? input.PhotoKey : ProductPhotos.Uploaded);
            this.db.Products.Add(product);
            if (photo is not null)
            {
                this.db.ProductImages.Add(new ProductImage(product, photo));
            }

            await this.db.SaveChangesAsync(cancellationToken);
            this.TempData["Message"] = "Товар добавлен. Добавьте партию для появления в каталоге.";
            return this.RedirectToAction(nameof(Index));
        }

        return this.View(input);
    }

    [HttpGet("products/{id:int}/photo")]
    public async Task<IActionResult> Photo(int id, CancellationToken cancellationToken)
    {
        var product = await this.db.Products.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null)
        {
            return this.NotFound();
        }

        this.ViewData["Product"] = product;
        return this.View(new ProductPhotoForm());
    }

    [HttpPost("products/{id:int}/photo"), ValidateAntiForgeryToken]
    [RequestSizeLimit(ProductImageService.MaxUploadBytes + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = ProductImageService.MaxUploadBytes)]
    public async Task<IActionResult> Photo(int id, ProductPhotoForm form, CancellationToken cancellationToken)
    {
        var product = await this.db.Products.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null)
        {
            return this.NotFound();
        }

        byte[]? photo = null;
        if (this.ModelState.IsValid && form.Photo is not null)
        {
            try
            {
                photo = await ProductImageService.PrepareAsync(form.Photo, cancellationToken);
            }
            catch (InvalidDataException exception)
            {
                this.ModelState.AddModelError(nameof(form.Photo), exception.Message);
            }
        }

        if (this.ModelState.IsValid && photo is not null)
        {
            var image = await this.db.ProductImages.SingleOrDefaultAsync(item => item.ProductId == id, cancellationToken);
            if (image is null)
            {
                this.db.ProductImages.Add(new ProductImage(product, photo));
            }
            else
            {
                image.Replace(photo);
            }

            product.ChangePhoto(ProductPhotos.Uploaded);
            await this.db.SaveChangesAsync(cancellationToken);
            this.TempData["Message"] = "Фотография товара обновлена.";
            return this.Redirect("/staff#products");
        }

        this.ViewData["Product"] = product;
        return this.View(form);
    }

    [HttpPost("products/{id:int}/photo/remove"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePhoto(int id, CancellationToken cancellationToken)
    {
        var product = await this.db.Products.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null)
        {
            return this.NotFound();
        }

        if (product.PhotoKey == ProductPhotos.Uploaded)
        {
            var image = await this.db.ProductImages.SingleOrDefaultAsync(item => item.ProductId == id, cancellationToken);
            if (image is not null)
            {
                this.db.ProductImages.Remove(image);
            }

            product.ChangePhoto(null);
            await this.db.SaveChangesAsync(cancellationToken);
            this.TempData["Message"] = "Загруженная фотография удалена.";
        }

        return this.Redirect("/staff#products");
    }

    [HttpGet("products/{id:int}/price")]
    public async Task<IActionResult> Price(int id, CancellationToken cancellationToken)
    {
        var product = await this.db.Products.FindAsync([id], cancellationToken);
        if (product is null)
        {
            return this.NotFound();
        }

        this.ViewData["ProductName"] = product.Name;
        return this.View(new PriceForm { Price = product.PriceKopecks / 100m });
    }

    [HttpPost("products/{id:int}/price"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Price(int id, PriceForm form, CancellationToken cancellationToken)
    {
        var product = await this.db.Products.FindAsync([id], cancellationToken);
        if (product is null)
        {
            return this.NotFound();
        }

        if (this.ModelState.IsValid)
        {
            product.ChangePrice(ToKopecks(form.Price));
            await this.db.SaveChangesAsync(cancellationToken);
            this.TempData["Message"] = "Цена обновлена. Цена существующих броней сохранена.";
            return this.RedirectToAction(nameof(Index));
        }

        this.ViewData["ProductName"] = product.Name;
        return this.View(form);
    }

    private DateOnly Today => DateOnly.FromDateTime(this.clock.GetUtcNow().UtcDateTime);

    private static string? NormalizeSearch(string? search)
    {
        var value = search?.Trim();
        return string.IsNullOrEmpty(value) ? null : value[..Math.Min(value.Length, 100)];
    }

    private static ReservationStatus? NormalizeStatus(ReservationStatus? status) =>
        status.HasValue && Enum.IsDefined(status.Value) ? status : null;

    private static BatchExpiryStatus? NormalizeBatchStatus(BatchExpiryStatus? status) =>
        status.HasValue && Enum.IsDefined(status.Value) ? status : null;

    private static StaffStockStatus? NormalizeStockStatus(StaffStockStatus? status) =>
        status.HasValue && Enum.IsDefined(status.Value) ? status : null;

    private static long ToKopecks(decimal price)
    {
        return checked((long)decimal.Round(price * 100, 0, MidpointRounding.AwayFromZero));
    }

    private async Task LoadProductsAsync(CancellationToken cancellationToken)
    {
        this.ViewData["Products"] = await this.db.Products.AsNoTracking().Where(item => item.IsActive)
            .OrderBy(item => item.Name).ToListAsync(cancellationToken);
    }
}
