using DeliveryService.Domain.Models.Statuses;

namespace DeliveryService.Services;

public static class TrackingLabels
{
    public static string Status(OrderStatus s) => s switch
    {
        OrderStatus.Created => "Оформлен",
        OrderStatus.InDelivery => "В доставке",
        OrderStatus.Delivered => "Доставлен",
        OrderStatus.Cancelled => "Отменён",
        _ => "Неизвестно"
    };

    public static string? Event(OrderEventType t) => t switch
    {
        OrderEventType.Created => "Заказ оформлен",
        OrderEventType.Assigned => "Передан курьеру",
        OrderEventType.ReturnedToQueue => "Ожидает курьера",
        OrderEventType.Delivered => "Доставлен",
        OrderEventType.Cancelled => "Отменён",
        _ => null   
    };
}