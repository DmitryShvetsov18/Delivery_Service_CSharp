using System.Security.Claims;
using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Infrastructure;
using DeliveryService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DeliveryService.Web.Models;

namespace DeliveryService.Web.Controllers;

[Authorize(Roles = "Courier")]
public class CourierController : Controller
{
    private readonly DeliveryDbContext _db;
    private readonly CourierService _courier;

    public CourierController(DeliveryDbContext db, CourierService courier)
    {
        _db = db;
        _courier = courier;
    }

    private long CurrentUserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private const int HistoryPageSize = 15;

    public async Task<IActionResult> Index()
    {
        var courier = await _db.Couriers.AsNoTracking().FirstAsync(c => c.Id == CurrentUserId);
        var today = await CourierStats.DeliveredTodayAsync(_db, courier.Id, DateTime.UtcNow);
        return View(new CourierCabinetViewModel(courier, today));
    }

    public async Task<IActionResult> Current()
    {
        var me = CurrentUserId;
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.CourierId == me && o.Status == OrderStatus.InDelivery);
        var flag = await _db.Couriers.AsNoTracking()
            .Where(c => c.Id == me)
            .Select(c => c.EndShiftAfterOrder)
            .FirstAsync();
        return View(new CurrentOrderViewModel(order, flag));  
    }

    [HttpGet]
    public async Task<IActionResult> Vehicle()
    {
        var c = await _db.Couriers.AsNoTracking().FirstAsync(c => c.Id == CurrentUserId);
        if (c.Status == CourierStatus.Busy)
        {
            TempData["Error"] = "Нельзя менять ТС, пока курьер занят";
            return RedirectToAction(nameof(Index));
        }

        return View(new VehicleViewModel
        {
            LengthCm = c.BodyLengthCm,
            WidthCm = c.BodyWidthCm,
            HeightCm = c.BodyHeightCm,
            CapacityKg = c.CarryingCapacityKg
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Vehicle(VehicleViewModel m)
    {
        if (!ModelState.IsValid) return View(m);

        return await Run(
            () => _courier.UpdateVehicleAsync(CurrentUserId, m.LengthCm, m.WidthCm, m.HeightCm, m.CapacityKg),
            nameof(Index),
            "Параметры ТС обновлены");
    }

    private async Task<IActionResult> Run(Func<Task> action, string redirectTo, string? success = null)
    {
        try
        {
            await action();
            if (success is not null) TempData["Message"] = success;
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Заказ только что изменился. Проверьте текущее состояние и повторите действие";
        }
        return RedirectToAction(redirectTo);
    }

    public async Task<IActionResult> History(int page = 1)
    {
        var me = CurrentUserId;

        var query = _db.Orders.AsNoTracking()
            .Where(o => o.CourierId == me
                     && (o.Status == OrderStatus.Delivered || o.Status == OrderStatus.Cancelled));

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)HistoryPageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(o => o.CompletedAt).ThenByDescending(o => o.Id)
            .Skip((page - 1) * HistoryPageSize).Take(HistoryPageSize)
            .Select(o => new { o.Id, o.ExternalNumber, o.DeliveryAddress, o.Status, o.AssignedAt, o.CompletedAt })
            .ToListAsync();

        var rows = items
            .Select(o => new HistoryRow(o.Id, o.ExternalNumber, o.DeliveryAddress, o.Status,
                o.AssignedAt, o.CompletedAt!.Value))
            .ToList();

        return View(new CourierHistoryViewModel(rows, page, totalPages, total));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> StartShift() => Run(() => _courier.StartShiftAsync(CurrentUserId), nameof(Index));

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> EndShift() => Run(() => _courier.EndShiftAsync(CurrentUserId), nameof(Index));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> FinishDelivery()
    {
        var endedShift = false;
        var result = await Run(
            async () => endedShift = await _courier.CompleteDeliveryAsync(CurrentUserId),
            nameof(Index));
        if (endedShift) TempData["Message"] = "Доставка завершена, смена закончена по вашему флажку";
        return result;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> EndShiftAfterOrder(bool value, bool fromCabinet = false) =>
        Run(() => _courier.SetEndShiftAfterOrderAsync(CurrentUserId, value),
            fromCabinet ? nameof(Index) : nameof(Current),
            value ? "После этого заказа смена завершится" : "Флажок снят, смена продолжится");

    private async Task<IActionResult> Run(Func<Task> action, string redirectTo)
    {
        try { await action(); }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Заказ только что изменился. Проверьте текущее состояние и повторите действие";
        }
        return RedirectToAction(redirectTo);
    }
}