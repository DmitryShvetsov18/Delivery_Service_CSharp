using System.Security.Cryptography;

namespace DeliveryService.Services;

public static class PublicCodeGenerator
{
    public const int CodeLength = 10;
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string Generate(int length = CodeLength)
    {
        var chars = new char[length];
        for (int i = 0; i < length; i++)
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return new string(chars);
    }

    public static bool TryNormalize(string? input, out string code)
    {
        code = (input ?? "").Trim().ToUpperInvariant();
        return code.Length == CodeLength && code.All(c => Alphabet.Contains(c));
    }
}