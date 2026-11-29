using DeliveryService.Domain.Services;

namespace DeliveryService.Tests.Services;

[TestFixture]
public class PhoneNormalizerTests
{
    [TestCase("+7 (999) 123-45-67", "79991234567")]
    [TestCase("8-999-123-45-67", "89991234567")]
    [TestCase("  123 45 ", "12345")]
    [TestCase("abc", "")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Digits_KeepsOnlyDigits(string? input, string expected) =>
        Assert.That(PhoneNormalizer.Digits(input), Is.EqualTo(expected));
}