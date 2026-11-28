using DeliveryService.Domain.Models.Roles;

namespace DeliveryService.Web.Models;

public record CourierCabinetViewModel(Courier Courier, int DeliveriesToday);