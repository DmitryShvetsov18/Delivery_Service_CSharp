using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DeliveryService.Services;

public static class CourierStats
{
    public static async Task<int> DeliveredTodayAsync(DeliveryDbContext db, long courierId, DateTime nowUtc)
    {
        var since = MoscowTime.StartOfDayUtc(nowUtc);
        return await db.Orders.AsNoTracking()
            .CountAsync(o => o.CourierId == courierId
                          && o.Status == OrderStatus.Delivered
                          && o.CompletedAt >= since);
    }

    public static async Task<Dictionary<long, int>> DeliveredTodayByCourierAsync(
        DeliveryDbContext db, IReadOnlyCollection<long> courierIds, DateTime nowUtc)
    {
        if (courierIds.Count == 0) return new Dictionary<long, int>();

        var since = MoscowTime.StartOfDayUtc(nowUtc);
        var ids = courierIds.ToList();
        return await db.Orders.AsNoTracking()
            .Where(o => o.Status == OrderStatus.Delivered
                     && o.CourierId != null
                     && ids.Contains(o.CourierId.Value)
                     && o.CompletedAt >= since)
            .GroupBy(o => o.CourierId!.Value)
            .Select(g => new { CourierId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourierId, x => x.Count);
    }
}