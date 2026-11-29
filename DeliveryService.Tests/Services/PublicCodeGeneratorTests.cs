using DeliveryService.Services;

namespace DeliveryService.Tests.Services;

[TestFixture]
public class PublicCodeGeneratorTests
{
    [Test]
    public void Generate_HasExpectedLengthAndAlphabet()
    {
        for (int i = 0; i < 200; i++)
        {
            var code = PublicCodeGenerator.Generate();
            Assert.That(code, Has.Length.EqualTo(PublicCodeGenerator.CodeLength));
            Assert.That(code, Does.Match("^[A-HJ-NP-Z2-9]+$"));
        }
    }

    [Test]
    public void Generate_ProducesDistinctCodes()
    {
        var codes = Enumerable.Range(0, 1000).Select(_ => PublicCodeGenerator.Generate()).ToHashSet();
        Assert.That(codes, Has.Count.EqualTo(1000));
    }

    [TestCase("ABCDEFGHJK", "ABCDEFGHJK")]
    [TestCase("  abcdefghjk  ", "ABCDEFGHJK")]
    public void TryNormalize_ValidCode_ReturnsNormalized(string input, string expected)
    {
        Assert.That(PublicCodeGenerator.TryNormalize(input, out var code), Is.True);
        Assert.That(code, Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("ABC")]
    [TestCase("ABCDEFGHJKL")] 
    [TestCase("ABCDEFGHI0")]     
    [TestCase("ABCDEFGHJ!")]
    public void TryNormalize_InvalidCode_ReturnsFalse(string? input) =>
        Assert.That(PublicCodeGenerator.TryNormalize(input, out _), Is.False);
}