namespace DeliveryService.Domain.Models;

public record DeliveryData(
    string Address, string LastName, string FirstName, string? MiddleName, string Phone);