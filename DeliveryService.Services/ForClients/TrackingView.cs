using DeliveryService.Domain.Models.Statuses;

namespace DeliveryService.Services;

public record TrackingEventView(string Title, DateTime TimeUtc);
public record TrackingView(
    OrderStatus Status,
    string StatusTitle,
    string CustomerName,
    string CustomerPhone,
    DateTime? CompletedAtUtc,
    IReadOnlyList<TrackingEventView> Events);