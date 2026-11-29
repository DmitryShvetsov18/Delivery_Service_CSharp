using DeliveryService.Infrastructure;
using DeliveryService.Services;
using DeliveryService.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
            m.Role, m.Login, m.Password,
            m.FirstName, m.LastName, m.MiddleName, m.ContactPhone,
            m.CompanyName, m.PickupAddress,
            m.LengthCm, m.WidthCm, m.HeightCm, m.CapacityKg));

        if (result.Status != CreateUserStatus.Created)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error);
            return View(m);
        }

        TempData["Message"] = $"Учётная запись «{m.Login.Trim()}» создана";
        return RedirectToAction(nameof(Index));
    }
}