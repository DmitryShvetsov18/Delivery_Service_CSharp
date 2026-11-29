using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Roles;

namespace DeliveryService.Tests.Services;

[TestFixture]
public class OrderChangeDeliveryDataTests
{
    private static readonly DeliveryData NewData =
        new("ул. Мира, 5", "Петров", "Пётр", "Петрович", "89990000000");

    private static Order NewOrder() => new(1, "EXT-1", "CODE1", "склад", "ул. Ленина, 1",
        "Иван", "Иванов", null, "+7 999 123-45-67",
        new[] { new OrderItem("Коробка", 1, 1m, 10m, 10m, 10m) });

    private static Courier NewCourier() =>
        new("c", "h", "Анна", "Курьерова", null, "+7 900 000-00-00", 100m, 100m, 100m, 50m);

    [Test]
    public void Created_UpdatesAllFields()
    {
        var order = NewOrder();
        order.ChangeDeliveryData(NewData);
        Assert.That(order.GetDeliveryData(), Is.EqualTo(NewData));
    }

    [Test]
    public void InDelivery_IsAllowed()
    {
        var order = NewOrder();
        order.AssignTo(NewCourier());
        Assert.DoesNotThrow(() => order.ChangeDeliveryData(NewData));
    }

    [Test]
    public void Delivered_Throws()
    {
        var order = NewOrder();
        order.AssignTo(NewCourier());
        order.Complete();
        Assert.Throws<InvalidOperationException>(() => order.ChangeDeliveryData(NewData));
    }

    [Test]
    public void Cancelled_Throws()
    {
        var order = NewOrder();
        order.Cancel();
        Assert.Throws<InvalidOperationException>(() => order.ChangeDeliveryData(NewData));
    }

    [Test]
    public void BlankAddress_Throws()
    {
        var order = NewOrder();
        Assert.Throws<ArgumentException>(() => order.ChangeDeliveryData(NewData with { Address = " " }));
    }

    [Test]
    public void BlankMiddleName_StoredAsNull()
    {
        var order = NewOrder();
        order.ChangeDeliveryData(NewData with { MiddleName = "  " });
        Assert.That(order.RecipientsMiddleName, Is.Null);
    }
}