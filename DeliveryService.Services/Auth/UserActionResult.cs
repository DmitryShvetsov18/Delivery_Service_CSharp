namespace DeliveryService.Services;

public enum UserActionResult { Done, NotFound, Unchanged, CourierBusy, SelfBlock, LastAdmin }

public record PasswordResetResult(string Login, string Password);