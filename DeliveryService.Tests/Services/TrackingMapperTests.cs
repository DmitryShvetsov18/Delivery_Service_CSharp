using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Roles;
using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Services;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DeliveryService.Tests.Services;

[TestFixture]
public class TrackingMapperTests
{
    private static Order NewOrder() => new(1, "EXT-1", "ABCDEFGHJK", "склад-секрет", "ул. Секретная, 1",
        "Иван", "Иванов", null, "+7 999 111-22-33",
        new[] { new OrderItem("Коробка", 1, 1m, 10m, 10m, 10m) });

    private static Customer NewCustomer() =>
        new("shop", "h", "Магазин", "Склад, 1", "+7 000 000-00-01");

    private static SupportEmployee NewStaff() => new("s", "h", "Анна", "Поддержкина", null);

    private static List<OrderEvent> NewEvents(Customer customer, SupportEmployee staff) => new()
    {
        new OrderEvent(0, OrderEventType.Created, null, OrderStatus.Created, customer, null, EventChannel.Web),
        new OrderEvent(0, OrderEventType.Assigned, OrderStatus.Created, OrderStatus.InDelivery, null, null, EventChannel.System),
        new OrderEvent(0, OrderEventType.DataChanged, OrderStatus.InDelivery, OrderStatus.InDelivery, staff,
            "адрес: ул. Секретная, 1 → ул. Новая, 2; телефон: +7 999 111-22-33 → 89990000000", EventChannel.Web),
        new OrderEvent(0, OrderEventType.ReturnedToQueue, OrderStatus.InDelivery, OrderStatus.Created, staff,
            "причина-секрет", EventChannel.Web),
        new OrderEvent(0, OrderEventType.Cancelled, OrderStatus.Created, OrderStatus.Cancelled, staff,
            "причина-отмены-секрет", EventChannel.Web)
    };

    [Test]
    public void Timeline_ContainsOnlyStatusChanges_WithClientLabels()
    {
        var customer = NewCustomer();
        var view = TrackingMapper.ToView(NewOrder(), customer, NewEvents(customer, NewStaff()));

        Assert.That(view.Events.Select(e => e.Title), Is.EqualTo(new[]
        {
            "Заказ оформлен", "Передан курьеру", "Ожидает курьера", "Отменён"
        }));
    }

    [Test]
    public void View_DoesNotContainRecipientDataOrComments()
    {
        var customer = NewCustomer();
        var view = TrackingMapper.ToView(NewOrder(), customer, NewEvents(customer, NewStaff()));

        var json = JsonSerializer.Serialize(view,
            new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

        Assert.Multiple(() =>
        {
            Assert.That(json, Does.Contain("Магазин"), "контрольная проверка: кириллица читается");
            Assert.That(json, Does.Not.Contain("Секретная"));
            Assert.That(json, Does.Not.Contain("999 111"));
            Assert.That(json, Does.Not.Contain("Иванов"));
            Assert.That(json, Does.Not.Contain("склад-секрет"));
            Assert.That(json, Does.Not.Contain("причина"));
            Assert.That(json, Does.Not.Contain("Поддержкина"));
        });
    }

    [Test]
    public void CompletedAt_ShownOnlyForFinalStatus()
    {
        var customer = NewCustomer();
        var created = NewOrder();
        var cancelled = NewOrder();
        cancelled.Cancel();

        Assert.Multiple(() =>
        {
            Assert.That(TrackingMapper.ToView(created, customer, []).CompletedAtUtc, Is.Null);
            Assert.That(TrackingMapper.ToView(cancelled, customer, []).CompletedAtUtc, Is.Not.Null);
            Assert.That(TrackingMapper.ToView(cancelled, customer, []).StatusTitle, Is.EqualTo("Отменён"));
        });
    }
}