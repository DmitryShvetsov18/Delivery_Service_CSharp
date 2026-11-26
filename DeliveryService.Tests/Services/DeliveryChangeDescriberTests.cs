using DeliveryService.Domain.Models;
using DeliveryService.Domain.Services;

namespace DeliveryService.Tests.Services;

[TestFixture]
public class DeliveryChangeDescriberTests
{
    private static readonly DeliveryData Base =
        new("ул. Ленина, 1", "Иванов", "Иван", null, "+7 999 123-45-67");

    [Test]
    public void NothingChanged_ReturnsEmptyString() =>
        Assert.That(DeliveryChangeDescriber.Describe(Base, Base with { }), Is.EqualTo(""));

    [Test]
    public void OnlyAddressChanged_DescribesOnlyAddress() =>
        Assert.That(
            DeliveryChangeDescriber.Describe(Base, Base with { Address = "ул. Мира, 5" }),
            Is.EqualTo("адрес: ул. Ленина, 1 → ул. Мира, 5"));

    [Test]
    public void AddressAndPhoneChanged_JoinedWithSemicolon() =>
        Assert.That(
            DeliveryChangeDescriber.Describe(Base, Base with { Address = "ул. Мира, 5", Phone = "89990000000" }),
            Is.EqualTo("адрес: ул. Ленина, 1 → ул. Мира, 5; телефон: +7 999 123-45-67 → 89990000000"));

    [Test]
    public void NameChanged_DescribedAsRecipient() =>
        Assert.That(
            DeliveryChangeDescriber.Describe(Base, Base with { LastName = "Петров", FirstName = "Пётр" }),
            Is.EqualTo("получатель: Иванов Иван → Петров Пётр"));

    [Test]
    public void MiddleNameAdded_DescribedAsRecipient() =>
        Assert.That(
            DeliveryChangeDescriber.Describe(Base, Base with { MiddleName = "Иванович" }),
            Is.EqualTo("получатель: Иванов Иван → Иванов Иван Иванович"));
}