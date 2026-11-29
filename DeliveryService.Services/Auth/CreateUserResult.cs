namespace DeliveryService.Services;

public enum CreateUserStatus { Created, Invalid, LoginTaken }

public record CreateUserResult(CreateUserStatus Status, IReadOnlyList<string> Errors,
    long? UserId = null, string? Password = null);