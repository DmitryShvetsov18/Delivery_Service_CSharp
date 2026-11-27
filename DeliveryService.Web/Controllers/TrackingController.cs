using DeliveryService.Infrastructure;
using DeliveryService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;

namespace DeliveryService.Web.Controllers;

[AllowAnonymous]
[EnableRateLimiting(TrackingRateLimitOptions.PolicyName)]
public class TrackingController : Controller
{
    private readonly DeliveryDbContext _db;

    public TrackingController(DeliveryDbContext db) => _db = db;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        base.OnActionExecuting(context);
    }

    [HttpGet("/track")]
    public IActionResult Index(string? code)
    {
        if (!Request.Query.ContainsKey("code")) return View();

        if (!PublicCodeGenerator.TryNormalize(code, out var normalized)) return CodeNotFound();
        return RedirectToAction(nameof(Show), new { code = normalized });
    }

    [HttpGet("/track/{code}")]
    public async Task<IActionResult> Show(string code)
    {
        if (!PublicCodeGenerator.TryNormalize(code, out var normalized)) return CodeNotFound();

        var head = await (from o in _db.Orders.AsNoTracking()
                          join c in _db.Customers.AsNoTracking() on o.CustomerId equals c.Id
                          where o.PublicCode == normalized
                          select new { Order = o, Customer = c }).FirstOrDefaultAsync();
        if (head is null) return CodeNotFound();

        var events = await _db.OrderEvents.AsNoTracking()
            .Where(e => e.OrderId == head.Order.Id)
            .ToListAsync();

        return View(TrackingMapper.ToView(head.Order, head.Customer, events));
    }

    private IActionResult CodeNotFound()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NotFound");
    }
}