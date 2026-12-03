using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Domain.Services;
using DeliveryService.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using DeliveryService.Services;
using DeliveryService.Web.Models;

namespace DeliveryService.Web.Controllers;

[Authorize(Roles = AppRoles.Staff)]
public class SupportController : Controller
{
    private const int SearchLimit = 50;
    private const int MinPhoneDigits = 4;
    private readonly DeliveryDbContext _db;
    private readonly OrderService _orders;
    private readonly CourierService _couriers;

    public SupportController(DeliveryDbContext db, OrderService orders, CourierService couriers)
    {
        _db = db;
        _orders = orders;
        _couriers = couriers;
    }

    private long CurrentUserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var queue = await ToRowsAsync(_db.Orders
            .Where(o => o.Status == OrderStatus.Created)
            .OrderBy(o => o.CreatedAt));

        var inDelivery = await ToRowsAsync(_db.Orders
            .Where(o => o.Status == OrderStatus.InDelivery)
            .OrderBy(o => o.AssignedAt));

        return View(new ActiveOrdersViewModel(queue, inDelivery));
    }

    public async Task<IActionResult> Search(string? phone)
    {
        var digits = PhoneNormalizer.Digits(phone);
        if (digits.Length < MinPhoneDigits)
        {
            var hint = phone is null ? null : $"Введите не менее {MinPhoneDigits} цифр телефона";
            return View(new SearchViewModel(phone ?? "", [], hint));
        }

        var rows = await ToRowsAsync(_db.Orders
            .Where(o => o.RecipientsPhoneNumber
                .Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "")
                .Contains(digits))
            .OrderByDescending(o => o.CreatedAt)
            .Take(SearchLimit));

        string? message = rows.Count == 0 ? "Заказы не найдены"
            : rows.Count == SearchLimit ? $"Показаны первые {SearchLimit}, уточните номер"
            : null;
        return View(new SearchViewModel(phone!, rows, message));
    }

    public async Task<IActionResult> Details(long id)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        var customerName = await _db.Customers.AsNoTracking()
            .Where(c => c.Id == order.CustomerId)
            .Select(c => c.Name)
            .FirstAsync();

        var courier = order.CourierId is { } courierId
            ? await _db.Couriers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courierId)
            : null;

        var events = await _db.OrderEvents.AsNoTracking()
            .Include(e => e.UserInitiator)
            .Where(e => e.OrderId == id)
            .OrderBy(e => e.EventDateTime).ThenBy(e => e.Id)
            .ToListAsync();

        return View(new OrderDetailsViewModel(order, customerName, courier, events));
    }


    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        if (!OrderStateRules.CanChangeDeliveryData(order.Status))
        {
            TempData["Error"] = "Данные заказа в этом статусе менять нельзя";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new EditDeliveryViewModel
        {
            Id = order.Id,
            Version = order.Version,   // уйдёт в скрытое поле формы
            DeliveryAddress = order.DeliveryAddress,
            RecipientLastName = order.RecipientsLastName,
            RecipientFirstName = order.RecipientsFirstName,
            RecipientMiddleName = order.RecipientsMiddleName,
            RecipientPhone = order.RecipientsPhoneNumber
        });
    }

    [HttpGet]
    public async Task<IActionResult> Cancel(long id)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        if (!OrderStateRules.CanCancelBySupport(order.Status))
        {
            TempData["Error"] = "Заказ в этом статусе отменить нельзя";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new CancelOrderViewModel
        {
            Id = order.Id,
            Version = order.Version,   
            ExternalNumber = order.ExternalNumber,
            InDelivery = order.Status == OrderStatus.InDelivery
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(CancelOrderViewModel m)
    {
        if (!ModelState.IsValid) return View(m);

        CancelResult result;
        try
        {
            result = await _orders.CancelBySupportAsync(CurrentUserId, m.Id, m.Version, m.Reason);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Заказ изменился, пока вы оформляли отмену. Заказ не отменён, показаны актуальные данные";
            return RedirectToAction(nameof(Details), new { id = m.Id });
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id = m.Id });
        }

        switch (result)
        {
            case CancelResult.Cancelled: TempData["Message"] = "Заказ отменён"; break;
            case CancelResult.NotAllowed: TempData["Error"] = "Заказ в этом статусе отменить нельзя"; break;
            default: return NotFound();
        }
        return RedirectToAction(nameof(Details), new { id = m.Id });
    }


    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditDeliveryViewModel m)
    {
        if (!ModelState.IsValid) return View(m);

        var data = new DeliveryData(
            m.DeliveryAddress.Trim(), m.RecipientLastName.Trim(), m.RecipientFirstName.Trim(),
            string.IsNullOrWhiteSpace(m.RecipientMiddleName) ? null : m.RecipientMiddleName.Trim(),
            m.RecipientPhone.Trim());

        ChangeDeliveryDataResult result;
        try
        {
            result = await _orders.ChangeDeliveryDataAsync(CurrentUserId, m.Id, m.Version, data);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Заказ изменился, пока вы редактировали форму. Ваши правки не сохранены, показаны актуальные данные";
            return RedirectToAction(nameof(Details), new { id = m.Id });
        }

        switch (result)
        {
            case ChangeDeliveryDataResult.Changed: TempData["Message"] = "Данные доставки изменены"; break;
            case ChangeDeliveryDataResult.NoChanges: TempData["Message"] = "Ничего не изменилось"; break;
            case ChangeDeliveryDataResult.NotAllowed: TempData["Error"] = "Данные заказа в этом статусе менять нельзя"; break;
            default: return NotFound();
        }
        return RedirectToAction(nameof(Details), new { id = m.Id });
    }

    [HttpGet]
    public async Task<IActionResult> ReturnToQueue(long id)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        if (!OrderStateRules.CanReturnToQueue(order.Status))
        {
            TempData["Error"] = "В очередь можно вернуть только заказ «В доставке»";
            return RedirectToAction(nameof(Details), new { id });
        }

        var courierName = await _db.Couriers.AsNoTracking()
            .Where(c => c.Id == order.CourierId)
            .Select(c => c.LastName + " " + c.FirstName)
            .FirstOrDefaultAsync();

        return View(new ReturnToQueueViewModel
        {
            Id = order.Id,
            Version = order.Version,
            ExternalNumber = order.ExternalNumber,
            CourierName = courierName
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReturnToQueue(ReturnToQueueViewModel m)
    {
        if (!ModelState.IsValid) return View(m);

        ReturnToQueueResult result;
        try
        {
            result = await _orders.ReturnToQueueAsync(CurrentUserId, m.Id, m.Version, m.Reason);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Заказ изменился, пока вы оформляли возврат. Возврат не выполнен, показаны актуальные данные";
            return RedirectToAction(nameof(Details), new { id = m.Id });
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id = m.Id });
        }

        switch (result)
        {
            case ReturnToQueueResult.Returned: TempData["Message"] = "Заказ возвращён в очередь"; break;
            case ReturnToQueueResult.NotAllowed: TempData["Error"] = "В очередь можно вернуть только заказ «В доставке»"; break;
            default: return NotFound();
        }
        return RedirectToAction(nameof(Details), new { id = m.Id });
    }

    public async Task<IActionResult> Couriers()
    {
        var couriers = await _db.Couriers.AsNoTracking()
            .Where(c => c.IsActive && c.Status != CourierStatus.OffShift)
            .OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
            .ToListAsync();

        var ids = couriers.Select(c => c.Id).ToList();
        var orders = await _db.Orders.AsNoTracking()
            .Where(o => o.Status == OrderStatus.InDelivery && o.CourierId != null && ids.Contains(o.CourierId.Value))
            .ToListAsync();

        var today = await CourierStats.DeliveredTodayByCourierAsync(
            _db, couriers.Select(c => c.Id).ToList(), DateTime.UtcNow);

        var rows = couriers
            .Select(c => new CourierRow(c, orders.FirstOrDefault(o => o.CourierId == c.Id), today.GetValueOrDefault(c.Id)))
            .ToList();
        return View(new CouriersViewModel(rows));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForceEndShift(long id)
    {
        ForceEndShiftResult result;
        try
        {
            result = await _couriers.ForceEndShiftAsync(CurrentUserId, id);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Состояние курьера или заказа только что изменилось. Смена не завершена, проверьте список и повторите";
            return RedirectToAction(nameof(Couriers));
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Couriers));
        }

        switch (result)
        {
            case ForceEndShiftResult.Done: TempData["Message"] = "Смена курьера завершена"; break;
            case ForceEndShiftResult.DoneOrderReturned: TempData["Message"] = "Смена завершена, заказ возвращён в очередь"; break;
            case ForceEndShiftResult.NotOnShift: TempData["Error"] = "Курьер уже не на смене"; break;
            default: return NotFound();
        }
        return RedirectToAction(nameof(Couriers));
    }

    private async Task<List<OrderRow>> ToRowsAsync(IQueryable<Order> query)
    {
        var orders = await query.AsNoTracking().ToListAsync();

        var courierIds = orders.Where(o => o.CourierId != null)
            .Select(o => o.CourierId!.Value).Distinct().ToList();
        var names = await _db.Couriers.AsNoTracking()
            .Where(c => courierIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.LastName + " " + c.FirstName);

        return orders
            .Select(o => new OrderRow(o, o.CourierId is { } id ? names.GetValueOrDefault(id) : null))
            .ToList();
    }
}