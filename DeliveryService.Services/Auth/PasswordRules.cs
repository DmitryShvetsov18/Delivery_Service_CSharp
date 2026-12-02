namespace DeliveryService.Services;

public static class PasswordRules
{
    public const int MinLength = 8;

    public const int MaxLength = 64;

    public static string? Validate(string? password) =>
        password is null || password.Length < MinLength || password.Length > MaxLength
            ? $"Пароль: от {MinLength} до {MaxLength} символов"
            : null;
}