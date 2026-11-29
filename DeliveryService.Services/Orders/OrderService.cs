using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Domain.Services;
using DeliveryService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using DeliveryService.Domain.Models.Roles;

namespace DeliveryService.Services;

public class OrderService
{
    private readonly DeliveryDbContext _db;
    private readonly AssignmentService _assignment;
    private readonly ExcludedCouriersStore _excluded;


    public OrderService(DeliveryDbContext db, AssignmentService assignment, ExcludedCouriersStore excluded)
    {
        _db = db;
        _assignment = assignment;
        _excluded = excluded;
    }

    public async Task<CreateOrderResult> CreateAsync(long customerId, CreateOrderData data, EventChannel channel)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == customerId && c.IsActive)
            ?? throw new InvalidOperationException("Заказчик не найден или заблокирован");

        var existing = await FindAsync(customerId, data.ExternalNumber);
        if (existing is not null) return new(CreateOrderStatus.Duplicate, existing);

        var items = data.Items
            .Select(i => new OrderItem(i.Name, i.Quantity, i.WeightKg, i.LengthCm, i.WidthCm, i.HeightCm))
            .ToList();

        var order = new Order(customer.Id, data.ExternalNumber, PublicCodeGenerator.Generate(),
            customer.PickupAddress, data.DeliveryAddress, data.RecipientFirstName,
            data.RecipientLastName, data.RecipientMiddleName, data.RecipientPhone, items);

        var fleet = await _db.Couriers.AsNoTracking().Where(c => c.IsActive).ToListAsync();
        if (!fleet.Any(c => CapacityChecker.Fits(order, c)))
            throw new DeliveryNotPossibleException();

        await using (var tx = await _db.Database.BeginTransactionAsync())
        {
            try
            {
                _db.Orders.Add(order);
                await _db.SaveChangesAsync();

                _db.OrderEvents.Add(new OrderEvent(order.Id, OrderEventType.Created,
                    null, OrderStatus.Created, customer, null, channel));
                await _db.SaveChangesAsync();

                await tx.CommitAsync();
            }
            catch (DbUpdateException)
            {
                _db.ChangeTracker.Clear();
                var dup = await FindAsync(customerId, data.ExternalNumber);
                if (dup is not null) return new(CreateOrderStatus.Duplicate, dup);
                throw;
            }
        }

        await _assignment.RunAsync();   

        var fresh = await FindAsync(customerId, data.ExternalNumber);
        return new(CreateOrderStatus.Created, fresh ?? order);
    }

    public async Task<CancelResult> CancelAsync(long customerId, long orderId, EventChannel channel)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();

        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({AssignmentService.LockKey})");
        _db.ChangeTracker.Clear();

        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerId == customerId);
        if (order is null) return CancelResult.NotFound;
        if (!OrderStateRules.CanCancelByCustomer(order.Status)) return CancelResult.NotAllowed;

        var customer = await _db.Customers.FirstAsync(c => c.Id == customerId);
        var before = order.Status;
        order.Cancel();
        _db.OrderEvents.Add(new OrderEvent(order.Id, OrderEventType.Cancelled,
            before, order.Status, customer, null, channel));

        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        _excluded.Remove(orderId);
        return CancelResult.Cancelled;
    }


    public async Task<ChangeDeliveryDataResult> ChangeDeliveryDataAsync(
    long staffId, long orderId, uint expectedVersion, DeliveryData data)
    {
        var staff = await _db.SupportStaff.FirstOrDefaultAsync(s => s.Id == staffId && s.IsActive)
            ?? throw new InvalidOperationException("Сотрудник не найден или заблокирован");

        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null) return ChangeDeliveryDataResult.NotFound;
        if (!OrderStateRules.CanChangeDeliveryData(order.Status)) return ChangeDeliveryDataResult.NotAllowed;

        _db.Entry(order).Property(o => o.Version).OriginalValue = expectedVersion;

        var changes = DeliveryChangeDescriber.Describe(order.GetDeliveryData(), data);
        if (changes.Length == 0) return ChangeDeliveryDataResult.NoChanges;

        order.ChangeDeliveryData(data);
        _db.OrderEvents.Add(new OrderEvent(order.Id, OrderEventType.DataChanged,
            order.Status, order.Status, staff, changes, EventChannel.Web));

        await _db.SaveChangesAsync();
        return ChangeDeliveryDataResult.Changed;
    }

    public async Task<CancelResult> CancelBySupportAsync(
    long staffId, long orderId, uint expectedVersion, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Причина отмены обязательна", nameof(reason));

        var courierFreed = false;

        await using (var tx = await _db.Database.BeginTransactionAsync())
        {
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({AssignmentService.LockKey})");
            _db.ChangeTracker.Clear();

            var staff = await _db.SupportStaff.FirstOrDefaultAsync(s => s.Id == staffId && s.IsActive)
                ?? throw new InvalidOperationException("Сотрудник не найден или заблокирован");

            var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId);
            if (order is null) return CancelResult.NotFound;
            if (!OrderStateRules.CanCancelBySupport(order.Status)) return CancelResult.NotAllowed;

            _db.Entry(order).Property(o => o.Version).OriginalValue = expectedVersion;

            var before = order.Status;
            if (before == OrderStatus.InDelivery)
            {
                var courier = await _db.Couriers.FirstAsync(c => c.Id == order.CourierId!.Value);
                courier.ReleaseFromOrder(); 
                courierFreed = true;
            }

            order.Cancel(); 
            _db.OrderEvents.Add(new OrderEvent(order.Id, OrderEventType.Cancelled,
                before, order.Status, staff, reason.Trim(), EventChannel.Web));

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        _excluded.Remove(orderId);
        if (courierFreed) await _assignment.RunAsync();

        return CancelResult.Cancelled;
    }


    public static async Task<long> ApplyReturnToQueueAsync(
    DeliveryDbContext db, Order order, SupportEmployee staff, string reason)
    {
        var courierId = order.CourierId!.Value;
        var courier = await db.Couriers.FirstAsync(c => c.Id == courierId);

        var before = order.Status;
        courier.ReleaseFromOrder(); 
        order.ReturnToQueue();       
        db.OrderEvents.Add(new OrderEvent(order.Id, OrderEventType.ReturnedToQueue,
            before, order.Status, staff, reason, EventChannel.Web));

        return courierId;
    }

    public async Task<ReturnToQueueResult> ReturnToQueueAsync(
        long staffId, long orderId, uint expectedVersion, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Причина возврата обязательна", nameof(reason));

        long courierId;

        await using (var tx = await _db.Database.BeginTransactionAsync())
        {
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({AssignmentService.LockKey})");
            _db.ChangeTracker.Clear();

            var staff = await _db.SupportStaff.FirstOrDefaultAsync(s => s.Id == staffId && s.IsActive)
                ?? throw new InvalidOperationException("Сотрудник не найден или заблокирован");

            var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId);
            if (order is null) return ReturnToQueueResult.NotFound;
            if (!OrderStateRules.CanReturnToQueue(order.Status)) return ReturnToQueueResult.NotAllowed;

            _db.Entry(order).Property(o => o.Version).OriginalValue = expectedVersion;

            courierId = await ApplyReturnToQueueAsync(_db, order, staff, reason.Trim());
            await _db.SaveChangesAsync();

            _excluded.Add(orderId, courierId);
            try { await tx.CommitAsync(); }
            catch { _excluded.Remove(orderId, courierId); throw; }
        }

        await _assignment.RunAsync();   
        return ReturnToQueueResult.Returned;
    }

    private Task<Order?> FindAsync(long customerId, string externalNumber) =>
        _db.Orders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.CustomerId == customerId && o.ExternalNumber == externalNumber);
}