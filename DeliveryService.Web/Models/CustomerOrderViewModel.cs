using DeliveryService.Domain.Models;
using DeliveryService.Services;

namespace DeliveryService.Web.Models;

/// <summary>Заказ и его хронология для кабинета заказчика.</summary>
public record CustomerOrderViewModel(Order Order, TrackingView Tracking);