using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Roles;
using DeliveryService.Domain.Models.Statuses;

namespace DeliveryService.Tests.Services;

[TestFixture]
public class OrderCancelTests
{
    private static Order NewOrder() => new(1, "EXT-1", "CODE1", "склад", "ул. Ленина, 1",
        "Иван", "Иванов", null, "+7 999 123-45-67",
        new[] { new OrderItem("Коробка", 1, 1m, 10m, 10m, 10m) });

    private static Courier NewCourier() =>
        new("c", "h", "Анна", "Курьерова", null, "+7 900 000-00-00", 100m, 100m, 100m, 50m);

    [Test]
    public void Cancel_FromCreated_SetsStatusAndCompletedAt()
    {
        var order = NewOrder();
        order.Cancel();
        Assert.Multiple(() =>
        {
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(order.CompletedAt, Is.Not.Null);
        });
    }

    [Test]
    public void Cancel_FromInDelivery_KeepsCourierForHistory()
    {
        var order = NewOrder();
        var courier = NewCourier();
        order.AssignTo(courier);
        order.Cancel();
        Assert.Multiple(() =>
        {
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(order.CourierId, Is.EqualTo(courier.Id));
        });
    }

    [Test]
    public void Cancel_Delivered_Throws()
    {
        var order = NewOrder();
        order.AssignTo(NewCourier());
        order.Complete();
        Assert.Throws<InvalidOperationException>(() => order.Cancel());
    }

    [Test]
    public void ReleaseFromOrder_BusyCourier_BecomesFreeWithoutCountingDelivery()
    {
        var courier = NewCourier();
        courier.StartShift();
        courier.TakeOrder();
        courier.ReleaseFromOrder();
        Assert.Multiple(() =>
        {
            Assert.That(courier.Status, Is.EqualTo(CourierStatus.Free));
            Assert.That(courier.DeliveriesToday, Is.EqualTo(0));
        });
    }

    [Test]
    public void ReleaseFromOrder_FreeCourier_Throws()
    {
        var courier = NewCourier();
        courier.StartShift();
        Assert.Throws<InvalidOperationException>(() => courier.ReleaseFromOrder());
    }
}