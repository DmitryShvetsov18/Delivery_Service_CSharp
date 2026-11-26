using DeliveryService.Domain.Models.Roles;
using DeliveryService.Domain.Models.Statuses;
using DeliveryService.Domain.Services;

namespace DeliveryService.Domain.Models
{
    public class Order
    {
        private Order() { } 
        public Order(long customerId, string externalNumber, string publicCode, string pickupAddress, string deliveryAddress, string recipientsFirstName, string recipientsLastName, string? recipientsMiddleName, string recipientsPhoneNumber, IReadOnlyList<OrderItem> orderItems)
        {
            if (orderItems is null || orderItems.Count == 0)
                throw new ArgumentException("Заказ должен содержать хотя бы одну позицию", nameof(orderItems));

            CustomerId = customerId;
            ExternalNumber = externalNumber;
            PublicCode = publicCode;
            PickupAddress = pickupAddress;
            DeliveryAddress = deliveryAddress;
            Status = OrderStatus.Created;
            RecipientsFirstName = recipientsFirstName;
            RecipientsLastName = recipientsLastName;
            RecipientsMiddleName = recipientsMiddleName;
            RecipientsPhoneNumber = recipientsPhoneNumber;
            CreatedAt = DateTime.UtcNow;
            _orderItems.AddRange(orderItems);
        }

        public long Id { get; private set; }
        public long CustomerId { get; private set; }
        public long? CourierId { get; private set; }
        public string? PublicCode { get; private set; }
        public string ExternalNumber { get; private set; }
        public string PickupAddress { get; private set; }
        public string DeliveryAddress { get; private set; } = null!;
        public OrderStatus Status { get; private set; }
        public string RecipientsFirstName { get; private set; } = null!;
        public string RecipientsLastName { get; private set; } = null!;
        public string? RecipientsMiddleName { get; private set; } = null!;
        public string RecipientsPhoneNumber { get; private set; } = null!;
        private readonly List<OrderItem> _orderItems = new List<OrderItem>();
        public IReadOnlyList<OrderItem> OrderItems => _orderItems;
        public DateTime CreatedAt { get; private set; }
        public DateTime? AssignedAt { get; private set; }
        public DateTime? CompletedAt { get; private set; }
        public uint Version { get; private set; }

        public decimal OrderTotalWeight => Services.OrderCalculator.CalculateOrderTotalWeight(this.OrderItems);
        public decimal OrderTotalVolume => Services.OrderCalculator.CalculateOrderTotalVolume(this.OrderItems);
        public TimeSpan WaitTime =>
            (AssignedAt ?? CompletedAt ?? DateTime.UtcNow) - CreatedAt;
        public TimeSpan? DeliveryTime =>
    AssignedAt is null ? null : (CompletedAt ?? DateTime.UtcNow) - AssignedAt.Value;

        public void AssignTo(Courier courier)
        {
            if (!OrderStateRules.CanAssign(Status))
                throw new InvalidOperationException("Назначить можно только заказ в статусе «Оформлен»");
            CourierId = courier.Id;
            Status = OrderStatus.InDelivery;
            AssignedAt = DateTime.UtcNow;
        }

        public void Complete()
        {
            if (!OrderStateRules.CanComplete(Status))
                throw new InvalidOperationException("Завершить можно только заказ «В доставке»");
            Status = OrderStatus.Delivered;
            CompletedAt = DateTime.UtcNow;
        }

        public DeliveryData GetDeliveryData() =>
    new(DeliveryAddress, RecipientsLastName, RecipientsFirstName, RecipientsMiddleName, RecipientsPhoneNumber);

        public void ChangeDeliveryData(DeliveryData data)
        {
            if (!OrderStateRules.CanChangeDeliveryData(Status))
                throw new InvalidOperationException("Менять данные доставки можно только у заказа «Оформлен» или «В доставке»");
            if (string.IsNullOrWhiteSpace(data.Address) || string.IsNullOrWhiteSpace(data.LastName)
                || string.IsNullOrWhiteSpace(data.FirstName) || string.IsNullOrWhiteSpace(data.Phone))
                throw new ArgumentException("Адрес, фамилия, имя и телефон получателя обязательны", nameof(data));

            DeliveryAddress = data.Address;
            RecipientsLastName = data.LastName;
            RecipientsFirstName = data.FirstName;
            RecipientsMiddleName = string.IsNullOrWhiteSpace(data.MiddleName) ? null : data.MiddleName;
            RecipientsPhoneNumber = data.Phone;
        }

        public void ReturnToQueue()
        {
            if (!OrderStateRules.CanReturnToQueue(Status))
                throw new InvalidOperationException("Вернуть в очередь можно только заказ «В доставке»");
            Status = OrderStatus.Created;
            CourierId = null;    
            AssignedAt = null;
        }

        public void Cancel()
        {
            if (!OrderStateRules.CanCancelBySupport(Status))
                throw new InvalidOperationException("Заказ уже в конечном статусе");
            Status = OrderStatus.Cancelled;
            CompletedAt = DateTime.UtcNow;
        }

    }
}
