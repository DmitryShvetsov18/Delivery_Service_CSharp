namespace DeliveryService.Domain.Services;

public static class PhoneNormalizer
{
    // «+7 (999) 123-45-67» → «79991234567»
    public static string Digits(string? phone) =>
        string.IsNullOrEmpty(phone) ? "" : new string(phone.Where(char.IsAsciiDigit).ToArray());
}