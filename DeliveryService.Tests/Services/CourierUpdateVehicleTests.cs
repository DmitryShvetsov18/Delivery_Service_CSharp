using DeliveryService.Domain.Models.Roles;

namespace DeliveryService.Tests.Services;

[TestFixture]
public class CourierUpdateVehicleTests
{
    private static Courier NewCourier() =>
        new("c1", "x", "Иван", "Большов", null, "+70000000002", 300, 180, 180, 1000);

    [Test]
    public void OffShiftCourier_UpdatesVehicle()
    {
        var c = NewCourier();
        c.UpdateVehicle(200, 100, 100, 500);

        Assert.That(c.BodyLengthCm, Is.EqualTo(200));
        Assert.That(c.CarryingCapacityKg, Is.EqualTo(500));
        Assert.That(c.BodyVolume, Is.EqualTo(2m));   // 200*100*100 см³ = 2 м³
    }

    [Test]
    public void FreeCourier_UpdatesVehicle()
    {
        var c = NewCourier();
        c.StartShift();
        Assert.DoesNotThrow(() => c.UpdateVehicle(200, 100, 100, 500));
    }

    [Test]
    public void BusyCourier_CannotUpdateVehicle()
    {
        var c = NewCourier();
        c.StartShift();
        c.TakeOrder();
        Assert.Throws<InvalidOperationException>(() => c.UpdateVehicle(200, 100, 100, 500));
    }

    [TestCase(0, 100, 100, 500)]
    [TestCase(200, -1, 100, 500)]
    [TestCase(200, 100, 0, 500)]
    [TestCase(200, 100, 100, 0)]
    public void NonPositiveValues_Throw(decimal l, decimal w, decimal h, decimal kg)
    {
        var c = NewCourier();
        Assert.Throws<ArgumentException>(() => c.UpdateVehicle(l, w, h, kg));
    }
}