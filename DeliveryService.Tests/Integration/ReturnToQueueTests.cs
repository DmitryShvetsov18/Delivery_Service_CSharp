using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Roles;
using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Services;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace DeliveryService.Tests.Integration;

[TestFixture]
public class ReturnToQueueTests : DbTestBase
{
    private static OrderItemData[] OrderA => new[]
    {
        new OrderItemData("Кроссовки", 2, 0.5m, 30, 20, 10),
        new OrderItemData("Куртка", 1, 1.2m, 40, 30, 8)
    };
    private static OrderItemData[] Fridge => new[] { new OrderItemData("Холодильник", 1, 60m, 70, 65, 180) };

    private async Task<long> CreateStaff()
    {
        await using var db = NewDb();
        var staff = new SupportEmployee("support-test", "x", "Анна", "Поддержкина", null);
        db.Add(staff);
        await db.SaveChangesAsync();
        return staff.Id;
    }

    private async Task<Order> GetOrder(string ext)
    {
        await using var db = NewDb();
        return await db.Orders.AsNoTracking().SingleAsync(o => o.ExternalNumber == ext);
    }

    private async Task<Courier> GetCourier(string login)
    {
        await using var db = NewDb();
        return await db.Couriers.AsNoTracking().SingleAsync(c => c.Login == login);
    }

    private async Task<ReturnToQueueResult> Return(long staffId, string ext)
    {
        var order = await GetOrder(ext);
        await using var db = NewDb();
        return await NewOrderService(db).ReturnToQueueAsync(staffId, order.Id, order.Version, "тест");
    }

    [Test]
    public async Task ReturnedOrder_GoesToAnotherCourier()
    {
        await CreateOrder("A", OrderA);        
        var staff = await CreateStaff();

        var result = await Return(staff, "A");

        var order = await GetOrder("A");
        var big = await GetCourier("courier1");
        var small = await GetCourier("courier2");
        await using var db = NewDb();
        var types = await db.OrderEvents.Where(e => e.OrderId == order.Id)
            .OrderBy(e => e.Id).Select(e => e.Type).ToListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ReturnToQueueResult.Returned));
            Assert.That(order.Status, Is.EqualTo(OrderStatus.InDelivery));
            Assert.That(order.CourierId, Is.EqualTo(big.Id));
            Assert.That(big.Status, Is.EqualTo(CourierStatus.Busy));
            Assert.That(small.Status, Is.EqualTo(CourierStatus.Free));
            Assert.That(types, Is.EqualTo(new[]
            {
                OrderEventType.Created, OrderEventType.Assigned,
                OrderEventType.ReturnedToQueue, OrderEventType.Assigned
            }));
        });
    }

    [Test]
    public async Task ReturnedOrder_StaysInQueue_WhenOnlyPreviousCourierFits()
    {
        await CreateOrder("BIG", Fridge);      
        var staff = await CreateStaff();

        var result = await Return(staff, "BIG");

        var order = await GetOrder("BIG");
        var big = await GetCourier("courier1");
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ReturnToQueueResult.Returned));
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Created));
            Assert.That(order.CourierId, Is.Null);
            Assert.That(order.AssignedAt, Is.Null);
            Assert.That(big.Status, Is.EqualTo(CourierStatus.Free));
        });
    }
}