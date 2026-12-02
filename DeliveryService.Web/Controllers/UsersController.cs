using DeliveryService.Infrastructure;
using DeliveryService.Services;
using DeliveryService.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DeliveryService.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController : Controller
{
    private readonly DeliveryDbContext _db;
    private readonly UserAdminService _users;

    public UsersController(DeliveryDbContext db, UserAdminService users)
    {
        _db = db;
        _users = users;
    }

    private long CurrentUserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync();
        return View(users.Select(UserRow.From).ToList());
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateUserViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel m)
    {
        if (!ModelState.IsValid) return View(m);

        var result = await _users.CreateAsync(new NewUserData(
    m.Role, m.Login,
    m.FirstName, m.LastName, m.MiddleName, m.ContactPhone,
    m.CompanyName, m.PickupAddress,
    m.LengthCm, m.WidthCm, m.HeightCm, m.CapacityKg));

        if (result.Status != CreateUserStatus.Created)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error);
            return View(m);
        }

        TempData["Message"] = $"Учётная запись «{m.Login.Trim()}» создана. Пароль: {result.Password} " +
                      "Он показан один раз, передайте его пользователю: сменить пароль можно в шапке («Сменить пароль»)";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Block(long id)
    {
        switch (await _users.BlockAsync(id, CurrentUserId))
        {
            case UserActionResult.Done: TempData["Message"] = "Учётная запись заблокирована"; break;
            case UserActionResult.Unchanged: TempData["Message"] = "Учётная запись уже заблокирована"; break;
            case UserActionResult.SelfBlock: TempData["Error"] = "Нельзя заблокировать самого себя"; break;
            case UserActionResult.LastAdmin:
                TempData["Error"] = "Нельзя заблокировать последнего активного администратора";
                break;
            case UserActionResult.CourierBusy:
                TempData["Error"] = "Курьер занят заказом. Сначала завершите его смену: «Поддержка» → «Курьеры»";
                break;
            default: return NotFound();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock(long id)
    {
        switch (await _users.UnblockAsync(id))
        {
            case UserActionResult.Done: TempData["Message"] = "Учётная запись разблокирована"; break;
            case UserActionResult.Unchanged: TempData["Message"] = "Учётная запись и так активна"; break;
            default: return NotFound();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(long id)
    {
        var reset = await _users.ResetPasswordAsync(id);
        if (reset is null) return NotFound();

        TempData["Message"] = $"Новый пароль для «{reset.Login}»: {reset.Password} " +
                      "Он показан один раз, передайте его пользователю: сменить пароль можно в шапке («Сменить пароль»)";
        return RedirectToAction(nameof(Index));
    }
}