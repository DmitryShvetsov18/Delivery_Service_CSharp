using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DeliveryService.Services;

public class CourierService
{
    private readonly DeliveryDbContext _db;
    private readonly AssignmentService _assignment;
    private readonly ExcludedCouriersStore _excluded;

    public CourierService(DeliveryDbContext db, AssignmentService assignment, ExcludedCouriersStore excluded)
    {
        _db = db;
        _assignment = assignment;
        _excluded = excluded;
    }

    public const string ForceEndShiftReason = "принудительное завершение смены";

    public async Task StartShiftAsync(long courierId)
    {
        var courier = await GetCourierAsync(courierId);
        courier.StartShift();
        await _db.SaveChangesAsync();
        await _assignment.RunAsync();  
    }

    public async Task UpdateVehicleAsync(long courierId, decimal lengthCm, decimal widthCm,
    decimal heightCm, decimal capacityKg)
    {
        await using (var tx = await _db.Database.BeginTransactionAsync())
        {
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({AssignmentService.LockKey})");
            _db.ChangeTracker.Clear();

            var courier = await GetCourierAsync(courierId);
            courier.UpdateVehicle(Math.Round(lengthCm, 1), Math.Round(widthCm, 1),
                Math.Round(heightCm, 1), Math.Round(capacityKg, 2));

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        await _assignment.RunAsync();
    }

    public async Task EndShiftAsync(long courierId)
    {
        var courier = await GetCourierAsync(courierId);
        courier.EndShift();
        await _db.SaveChangesAsync();
    }

    public async Task<bool> CompleteDeliveryAsync(long courierId)
    {
        var courier = await GetCourierAsync(courierId);
        var order = await _db.Orders
            .FirstOrDefaultAsync(o => o.CourierId == courierId && o.Status == OrderStatus.InDelivery)
            ?? throw new InvalidOperationException("У вас нет заказа в доставке");

        var before = order.Status;
        order.Complete();
        var endedShift = courier.FinishDelivery();  
        _db.OrderEvents.Add(new OrderEvent(order.Id, OrderEventType.Delivered,
            before, order.Status, courier, null, EventChannel.Web));

        await _db.SaveChangesAsync();

        if (!endedShift) await _assignment.RunAsync();
        return endedShift;
    }

    public async Task SetEndShiftAfterOrderAsync(long courierId, bool value)
    {
        var courier = await GetCourierAsync(courierId);
        courier.SetEndShiftAfterOrder(value);   
        await _db.SaveChangesAsync();
    }

    public async Task<ForceEndShiftResult> ForceEndShiftAsync(long staffId, long courierId)
    {
        long? returnedOrderId = null;

        await using (var tx = await _db.Database.BeginTransactionAsync())
        {
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({AssignmentService.LockKey})");
            _db.ChangeTracker.Clear();

            var staff = await _db.SupportStaff.FirstOrDefaultAsync(s => s.Id == staffId && s.IsActive)
                ?? throw new InvalidOperationException("Сотрудник не найден или заблокирован");

            var courier = await _db.Couriers.FirstOrDefaultAsync(c => c.Id == courierId && c.IsActive);
            if (courier is null) return ForceEndShiftResult.NotFound;
            if (courier.Status == CourierStatus.OffShift) return ForceEndShiftResult.NotOnShift;

            if (courier.Status == CourierStatus.Busy)
            {
                var order = await _db.Orders
                    .FirstOrDefaultAsync(o => o.CourierId == courierId && o.Status == OrderStatus.InDelivery)
                    ?? throw new InvalidOperationException("У занятого курьера не найден заказ в доставке");

                
                await OrderService.ApplyReturnToQueueAsync(_db, order, staff, ForceEndShiftReason);
                returnedOrderId = order.Id;
            }

            courier.EndShift();   
            await _db.SaveChangesAsync();

            if (returnedOrderId is { } orderId)
            {
                _excluded.Add(orderId, courierId);
                try { await tx.CommitAsync(); }
                catch { _excluded.Remove(orderId, courierId); throw; }
            }
            else
            {
                await tx.CommitAsync();
            }
        }

        if (returnedOrderId is null) return ForceEndShiftResult.Done;

        await _assignment.RunAsync();
        return ForceEndShiftResult.DoneOrderReturned;
    }

    private async Task<Domain.Models.Roles.Courier> GetCourierAsync(long id) =>
        await _db.Couriers.FirstOrDefaultAsync(c => c.Id == id && c.IsActive)
            ?? throw new InvalidOperationException("Курьер не найден или заблокирован");
}