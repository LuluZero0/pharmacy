namespace Pharmacy.Web.Controllers;

using System.Data.Common;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Infrastructure;
using Pharmacy.Web.Models;

/// <summary>Корректировка партий и журнал изменений для сотрудника.</summary>
[Authorize(Roles = "Staff")]
[Route("staff")]
public sealed class StaffStockController(PharmacyDbContext db, StockAdjustmentService adjustments,
    TimeProvider clock, ILogger<StaffStockController> logger) : Controller
{
    private readonly PharmacyDbContext db = db;
    private readonly StockAdjustmentService adjustments = adjustments;
    private readonly TimeProvider clock = clock;
    private readonly ILogger<StaffStockController> logger = logger;
    private const int JournalPageSize = 25;

    [HttpGet("batches/{id:int}/adjust")]
    public async Task<IActionResult> Adjust(int id, CancellationToken cancellationToken)
    {
        var row = await this.LoadBatchAsync(id, cancellationToken);
        if (row is null)
        {
            return this.NotFound();
        }

        this.ViewData["Batch"] = row;
        return this.View(new StockAdjustmentForm { Quantity = row.Batch.Quantity, Version = row.Batch.Version });
    }

    [HttpPost("batches/{id:int}/adjust"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjust(int id, StockAdjustmentForm form, CancellationToken cancellationToken)
    {
        var row = await this.LoadBatchAsync(id, cancellationToken);
        if (row is null)
        {
            return this.NotFound();
        }

        if (this.ModelState.IsValid)
        {
            var employeeId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (employeeId is null)
            {
                return this.Forbid();
            }

            try
            {
                await this.adjustments.AdjustAsync(id, form.Quantity!.Value, form.Version!.Value,
                    form.Reason, employeeId, cancellationToken);
                this.TempData["Message"] = "Остаток партии изменён.";
                return this.Redirect("/staff#batches");
            }
            catch (DbUpdateConcurrencyException)
            {
                this.TempData["Error"] = "Партия изменилась. Проверьте текущий остаток и повторите корректировку.";
                return this.RedirectToAction(nameof(Adjust), new { id });
            }
            catch (InvalidOperationException exception)
            {
                this.ModelState.AddModelError(string.Empty, exception.Message);
            }
            catch (Exception exception) when (exception is DbUpdateException or DbException)
            {
                this.logger.LogWarning(exception, "Не удалось изменить остаток партии {BatchId}", id);
                this.ModelState.AddModelError(string.Empty, "Не удалось сохранить изменение. Обновите страницу и повторите попытку.");
            }
        }

        this.ViewData["Batch"] = row;
        return this.View(form);
    }

    [HttpGet("stock-adjustments")]
    public async Task<IActionResult> Journal(int page, CancellationToken cancellationToken)
    {
        var query = from adjustment in this.db.StockAdjustments.AsNoTracking()
                    join batch in this.db.Batches.AsNoTracking() on adjustment.BatchId equals batch.Id
                    join product in this.db.Products.AsNoTracking() on batch.ProductId equals product.Id
                    join employee in this.db.Users.AsNoTracking() on adjustment.EmployeeId equals employee.Id
                    orderby adjustment.Id descending
                    select new StockAdjustmentJournalRow(batch.Id, product.Name, batch.Series, adjustment.PreviousQuantity,
                        adjustment.NewQuantity, adjustment.Reason, employee.UserName ?? "", adjustment.ChangedAtUtc);
        var total = await query.CountAsync(cancellationToken);
        var pageCount = total == 0 ? 1 : (total - 1) / JournalPageSize + 1;
        page = Math.Clamp(page, 1, pageCount);
        var rows = await query.Skip((page - 1) * JournalPageSize).Take(JournalPageSize).ToListAsync(cancellationToken);
        return this.View(new StockAdjustmentJournal(rows, page, pageCount));
    }

    private async Task<StaffBatchRow?> LoadBatchAsync(int id, CancellationToken cancellationToken)
    {
        var item = await (from batch in this.db.Batches.AsNoTracking()
                          join product in this.db.Products.AsNoTracking() on batch.ProductId equals product.Id
                          where batch.Id == id
                          select new { Batch = batch, ProductName = product.Name }).SingleOrDefaultAsync(cancellationToken);
        var today = DateOnly.FromDateTime(this.clock.GetUtcNow().UtcDateTime);
        return item is null ? null : new StaffBatchRow(item.Batch, item.ProductName, item.Batch.GetExpiryStatus(today));
    }
}
