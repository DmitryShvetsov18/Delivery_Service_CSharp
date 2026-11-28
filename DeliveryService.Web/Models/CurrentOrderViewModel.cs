using DeliveryService.Domain.Models;

namespace DeliveryService.Web.Models;

public record CurrentOrderViewModel(Order? Order, bool EndShiftAfterOrder);