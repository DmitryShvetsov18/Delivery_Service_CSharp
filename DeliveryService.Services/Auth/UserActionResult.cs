namespace DeliveryService.Services;

public enum UserActionResult { Done, NotFound, Unchanged, CourierBusy }

public record PasswordResetResult(string Login, string Password);