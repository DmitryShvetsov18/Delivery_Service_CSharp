using DeliveryService.Services;

namespace DeliveryService.Tests.Services;

[TestFixture]
public class ExcludedCouriersStoreTests
{
    [Test]
    public void Add_MakesCourierExcludedOnlyForThatOrder()
    {
        var store = new ExcludedCouriersStore();
        store.Add(1, 10);
        Assert.Multiple(() =>
        {
            Assert.That(store.IsExcluded(1, 10), Is.True);
            Assert.That(store.IsExcluded(1, 11), Is.False);
            Assert.That(store.IsExcluded(2, 10), Is.False);
        });
    }

    [Test]
    public void Remove_ByOrder_ClearsAllCouriers()
    {
        var store = new ExcludedCouriersStore();
        store.Add(1, 10);
        store.Add(1, 11);
        store.Remove(1);
        Assert.Multiple(() =>
        {
            Assert.That(store.IsExcluded(1, 10), Is.False);
            Assert.That(store.IsExcluded(1, 11), Is.False);
        });
    }

    [Test]
    public void Remove_ByCourier_KeepsOthers()
    {
        var store = new ExcludedCouriersStore();
        store.Add(1, 10);
        store.Add(1, 11);
        store.Remove(1, 10);
        Assert.Multiple(() =>
        {
            Assert.That(store.IsExcluded(1, 10), Is.False);
            Assert.That(store.IsExcluded(1, 11), Is.True);
        });
    }
}