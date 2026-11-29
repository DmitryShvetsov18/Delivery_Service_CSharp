using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Services;
using Microsoft.EntityFrameworkCore;

namespace DeliveryService.Tests.Integration;

[TestFixture]
public class CourierVehicleTests : DbTestBase
{
    [Test]
    public async Task UpdateVehicle_FreeCourier_TakesWaitingOrder()
    {
        await using (var db = NewDb())
        {
            var big = await db.Couriers.FirstAsync(c => c.LastName == "Большов");
            big.EndShift();
            await db.SaveChangesAsync();
        }

        var created = await CreateOrder("V1", new OrderItemData("Холодильник", 1, 60m, 70, 65, 180));
        Assert.That(created.Order.Status, Is.EqualTo(OrderStatus.Created));

        long smallId;
        await using (var db = NewDb())
        {
            smallId = (await db.Couriers.FirstAsync(c => c.LastName == "Малов")).Id;
            await NewCourierService(db).UpdateVehicleAsync(smallId, 300, 180, 180, 1000);
        }

        await using var check = NewDb();
        var order = await check.Orders.AsNoTracking().FirstAsync(o => o.Id == created.Order.Id);
        Assert.That(order.Status, Is.EqualTo(OrderStatus.InDelivery));
        Assert.That(order.CourierId, Is.EqualTo(smallId));
    }

    [Test]
    public async Task UpdateVehicle_BusyCourier_IsRejectedAndNothingChanges()
    {
        await CreateOrder("V2", new OrderItemData("Книга", 1, 0.5m, 20, 15, 3));

        await using var db = NewDb();
        var busy = await db.Couriers.AsNoTracking().FirstAsync(c => c.Status == CourierStatus.Busy);

        await using var db2 = NewDb();
        Assert.ThatAsync(
            () => NewCourierService(db2).UpdateVehicleAsync(busy.Id, 10, 10, 10, 10),
            Throws.TypeOf<InvalidOperationException>());

        await using var check = NewDb();
        var after = await check.Couriers.AsNoTracking().FirstAsync(c => c.Id == busy.Id);
        Assert.That(after.BodyLengthCm, Is.EqualTo(busy.BodyLengthCm));
        Assert.That(after.CarryingCapacityKg, Is.EqualTo(busy.CarryingCapacityKg));
    }
}