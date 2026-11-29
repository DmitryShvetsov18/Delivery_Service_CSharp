using System.Text.RegularExpressions;
using DeliveryService.Domain.Models.Roles;

namespace DeliveryService.Services;

public record NewUserData(
    UserRole Role,
    string Login,
    string Password,
    string? FirstName,
    string? LastName,
    string? MiddleName,
    string? ContactPhone,
    string? CompanyName,
    string? PickupAddress,
    decimal? LengthCm,
    decimal? WidthCm,
    decimal? HeightCm,
    decimal? CapacityKg)
{
    private static readonly Regex LoginPattern = new(@"^[A-Za-z0-9._\-]+$", RegexOptions.Compiled);
    private static readonly Regex PhonePattern = new(@"^\+?[0-9\s\-()]{5,20}$", RegexOptions.Compiled);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        var login = Login?.Trim() ?? "";
        if (login.Length is < 3 or > 64 || !LoginPattern.IsMatch(login))
            errors.Add("Логин: 3–64 символа, латинские буквы, цифры, точка, подчёркивание, дефис");

        var passwordLength = Password?.Length ?? 0;
        if (passwordLength is < 8 or > 64)
            errors.Add("Пароль: от 8 до 64 символов");

        switch (Role)
        {
            case UserRole.Customer:
                RequireText(errors, CompanyName, "название компании", 200);
                RequirePhone(errors);
                RequireText(errors, PickupAddress, "адрес отправки", int.MaxValue);
                break;

            case UserRole.Courier:
                RequireNames(errors);
                RequirePhone(errors);
                RequireRange(errors, LengthCm, "длина кузова", 1m, 1000m, "см");
                RequireRange(errors, WidthCm, "ширина кузова", 1m, 1000m, "см");
                RequireRange(errors, HeightCm, "высота кузова", 1m, 1000m, "см");
                RequireRange(errors, CapacityKg, "грузоподъёмность", 1m, 5000m, "кг");
                break;

            case UserRole.Support:
            case UserRole.Admin:
                RequireNames(errors);
                break;

            default:
                errors.Add("Неизвестная роль");
                break;
        }

        return errors;
    }

    private void RequireNames(List<string> errors)
    {
        RequireText(errors, LastName, "фамилия", 100);
        RequireText(errors, FirstName, "имя", 100);
        if (!string.IsNullOrWhiteSpace(MiddleName) && MiddleName.Trim().Length > 100)
            errors.Add("Отчество: не длиннее 100 символов");
    }

    private void RequirePhone(List<string> errors)
    {
        var phone = ContactPhone?.Trim() ?? "";
        if (phone.Length == 0) errors.Add("Укажите телефон");
        else if (!PhonePattern.IsMatch(phone)) errors.Add("Телефон: цифры, пробелы, +, -, скобки (5–20 символов)");
    }

    private static void RequireText(List<string> errors, string? value, string title, int maxLength)
    {
        var text = value?.Trim() ?? "";
        if (text.Length == 0) errors.Add($"Укажите {title}");
        else if (text.Length > maxLength) errors.Add($"Поле «{title}» не длиннее {maxLength} символов");
    }

    private static void RequireRange(List<string> errors, decimal? value, string title,
        decimal min, decimal max, string unit)
    {
        if (value is null || value < min || value > max)
            errors.Add($"Укажите {title}: от {min:0} до {max:0} {unit}");
    }
}