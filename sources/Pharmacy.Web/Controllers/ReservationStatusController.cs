namespace Pharmacy.Web.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Domain;
using Pharmacy.Infrastructure;
using Pharmacy.Web.Models;

/// <summary>Показывает статус брони по выданному посетителю коду.</summary>
[Route("reservation-status")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ReservationStatusController(PharmacyDbContext db) : Controller
{
    private readonly PharmacyDbContext db = db;

    [HttpGet]
    public IActionResult Index() => this.View();

    [HttpPost, EnableRateLimiting("reservation-status")]
    public async Task<IActionResult> Lookup([FromForm] string? code, CancellationToken cancellationToken)
    {
        if (ReservationTrackingCode.TryNormalize(code, out var normalized))
        {
            var result = await (from reservation in this.db.Reservations.AsNoTracking()
                                join product in this.db.Products.AsNoTracking() on reservation.ProductId equals product.Id
                                where reservation.TrackingCode == normalized
                                select new ReservationStatusDetails(reservation.Id, product.Name, reservation.Quantity,
                                    reservation.UnitPriceKopecks, reservation.CreatedAtUtc, reservation.Status))
                .SingleOrDefaultAsync(cancellationToken);
            if (result is not null)
            {
                return this.View("Index", result);
            }
        }

        this.ModelState.Clear();
        this.ModelState.AddModelError(string.Empty, "Бронь не найдена. Проверьте код и повторите попытку.");
        return this.View("Index");
    }
}
