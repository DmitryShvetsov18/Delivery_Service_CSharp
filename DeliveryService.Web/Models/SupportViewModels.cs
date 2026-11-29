using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Roles;
using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Domain.Services;

namespace DeliveryService.Web.Models;

public record OrderRow(Order Order, string? CourierName);
public record ActiveOrdersViewModel(IReadOnlyList<OrderRow> Queue, IReadOnlyList<OrderRow> InDelivery);
public record SearchViewModel(string Phone, IReadOnlyList<OrderRow> Rows, string? Message);
public record CourierRow(Courier Courier, Order? CurrentOrder, int DeliveriesToday);
public record CouriersViewModel(IReadOnlyList<CourierRow> Rows);

public record OrderDetailsViewModel(
    Order Order, string CustomerName, Courier? Courier, IReadOnlyList<OrderEvent> Events)
{
    public bool Editable => OrderStateRules.CanChangeDeliveryData(Order.Status);
    public bool CanCancel => OrderStateRules.CanCancelBySupport(Order.Status);
    public bool CanReturnToQueue => OrderStateRules.CanReturnToQueue(Order.Status);
}

public static class StatusNames
{
    public static string Of(OrderStatus s) => s switch
    {
        OrderStatus.Created => "Оформлен",
        OrderStatus.InDelivery => "В доставке",
        OrderStatus.Delivered => "Доставлен",
        OrderStatus.Cancelled => "Отменён",
        _ => s.ToString()
    };

    public static string Of(CourierStatus s) => s switch
    {
        CourierStatus.Free => "Свободен",
        CourierStatus.Busy => "Занят",
        CourierStatus.OffShift => "Не на смене",
        _ => s.ToString()
    };

    public static string Of(OrderEventType t) => t switch
    {
        OrderEventType.Created => "Создан",
        OrderEventType.Assigned => "Назначен курьеру",
        OrderEventType.Delivered => "Доставлен",
        OrderEventType.Cancelled => "Отменён",
        OrderEventType.ReturnedToQueue => "Возвращён в очередь",
        OrderEventType.DataChanged => "Изменены данные",
        _ => t.ToString()
    };

    public static string Of(EventChannel c) => c switch
    {
        EventChannel.Web => "Веб",
        EventChannel.Api => "API",
        EventChannel.System => "Система",
        _ => c.ToString()
    };
}