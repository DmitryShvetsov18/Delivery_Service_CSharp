using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Roles;
using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Services;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace DeliveryService.Tests.Integration;

[TestFixture]
public class ForceEndShiftTests : DbTestBase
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

    private async Task<ForceEndShiftResult> ForceEnd(long staffId, string courierLogin)
    {
        var courier = await GetCourier(courierLogin);
        await using var db = NewDb();
        return await NewCourierService(db).ForceEndShiftAsync(staffId, courier.Id);
    }

    [Test]
    public async Task BusyCourier_OrderGoesToAnotherCourier_AndShiftEnds()
    {
        await CreateOrder("A", OrderA);     
        var staff = await CreateStaff();

        var result = await ForceEnd(staff, "courier2");

        var order = await GetOrder("A");
        var small = await GetCourier("courier2");
        var big = await GetCourier("courier1");
        await using var db = NewDb();
        var returned = await db.OrderEvents
            .SingleAsync(e => e.OrderId == order.Id && e.Type == OrderEventType.ReturnedToQueue);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ForceEndShiftResult.DoneOrderReturned));
            Assert.That(small.Status, Is.EqualTo(CourierStatus.OffShift));
            Assert.That(order.Status, Is.EqualTo(OrderStatus.InDelivery));
            Assert.That(order.CourierId, Is.EqualTo(big.Id));
            Assert.That(returned.Comment, Is.EqualTo(CourierService.ForceEndShiftReason));
            Assert.That(returned.UserInitiatorId, Is.EqualTo(staff));
        });
    }

    [Test]
    public async Task BusyCourier_OrderStaysInQueue_WhenOnlyHeFits()
    {
        await CreateOrder("BIG", Fridge);      
        var staff = await CreateStaff();

        var result = await ForceEnd(staff, "courier1");

        var order = await GetOrder("BIG");
        var big = await GetCourier("courier1");
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ForceEndShiftResult.DoneOrderReturned));
            Assert.That(big.Status, Is.EqualTo(CourierStatus.OffShift));
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Created));
            Assert.That(order.CourierId, Is.Null);
        });
    }

    [Test]
    public async Task FreeCourier_JustLeavesShift_NoEventsWritten()
    {
        var staff = await CreateStaff();

        var result = await ForceEnd(staff, "courier2");

        var small = await GetCourier("courier2");
        await using var db = NewDb();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ForceEndShiftResult.Done));
            Assert.That(small.Status, Is.EqualTo(CourierStatus.OffShift));
            Assert.That(db.OrderEvents.Count(), Is.EqualTo(0));
        });
    }

    [Test]
    public async Task CourierAlreadyOffShift_ReturnsNotOnShift()
    {
        var staff = await CreateStaff();
        await ForceEnd(staff, "courier2");

        var result = await ForceEnd(staff, "courier2");

        Assert.That(result, Is.EqualTo(ForceEndShiftResult.NotOnShift));
    }
}