using DeliveryService.Domain.Models;
using DeliveryService.Domain.Models.Roles;
using DeliveryService.Domain.Services;

namespace DeliveryService.Services;

public static class TrackingMapper
{
    public static TrackingView ToView(Order order, Customer customer, IEnumerable<OrderEvent> events)
    {
        var timeline = events
            .OrderBy(e => e.EventDateTime).ThenBy(e => e.Id)
            .Select(e => (Title: TrackingLabels.Event(e.Type), Time: e.EventDateTime))
            .Where(x => x.Title is not null)
            .Select(x => new TrackingEventView(x.Title!, x.Time))
            .ToList();

        // время завершения только для финальных статусов
        DateTime? completed = OrderStateRules.IsFinal(order.Status) ? order.CompletedAt : null;

        return new TrackingView(order.Status, TrackingLabels.Status(order.Status),
            customer.Name, customer.ContactPhone, completed, timeline);
    }
}