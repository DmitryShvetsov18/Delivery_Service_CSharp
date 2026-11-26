using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Roles;
using DeliveryService.Domain.Models.Statuses;

namespace DeliveryService.Tests.Services;

[TestFixture]
public class OrderReturnToQueueTests
{
    private static Order NewOrder() => new(1, "EXT-1", "CODE1", "склад", "ул. Ленина, 1",
        "Иван", "Иванов", null, "+7 999 123-45-67",
        new[] { new OrderItem("Коробка", 1, 1m, 10m, 10m, 10m) });

    private static Courier NewCourier() =>
        new("c", "h", "Анна", "Курьерова", null, "+7 900 000-00-00", 100m, 100m, 100m, 50m);

    [Test]
    public void InDelivery_BecomesCreated_WithoutCourier()
    {
        var order = NewOrder();
        order.AssignTo(NewCourier());
        order.ReturnToQueue();
        Assert.Multiple(() =>
        {
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Created));
            Assert.That(order.CourierId, Is.Null);
            Assert.That(order.AssignedAt, Is.Null);
        });
    }

    [Test]
    public void Created_Throws() =>
        Assert.Throws<InvalidOperationException>(() => NewOrder().ReturnToQueue());

    [Test]
    public void Delivered_Throws()
    {
        var order = NewOrder();
        order.AssignTo(NewCourier());
        order.Complete();
        Assert.Throws<InvalidOperationException>(() => order.ReturnToQueue());
    }
}