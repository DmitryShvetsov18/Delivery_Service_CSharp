using System.Collections.Concurrent;

namespace DeliveryService.Services;

public class ExcludedCouriersStore
{
    private readonly ConcurrentDictionary<long, HashSet<long>> _byOrder = new();

    public void Add(long orderId, long courierId) =>
        _byOrder.AddOrUpdate(orderId,
            _ => new HashSet<long> { courierId },
            (_, set) => { lock (set) set.Add(courierId); return set; });

    public bool IsExcluded(long orderId, long courierId)
    {
        if (!_byOrder.TryGetValue(orderId, out var set)) return false;
        lock (set) return set.Contains(courierId);
    }

    public void Remove(long orderId) => _byOrder.TryRemove(orderId, out _);

    public void Remove(long orderId, long courierId)
    {
        if (_byOrder.TryGetValue(orderId, out var set))
            lock (set) set.Remove(courierId);
    }
}