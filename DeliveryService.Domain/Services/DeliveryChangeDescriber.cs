using DeliveryService.Domain.Models;

namespace DeliveryService.Domain.Services;

public static class DeliveryChangeDescriber
{
    public static string Describe(DeliveryData before, DeliveryData after)
    {
        var parts = new List<string>();
        Add(parts, "адрес", before.Address, after.Address);
        Add(parts, "получатель", FullName(before), FullName(after));
        Add(parts, "телефон", before.Phone, after.Phone);
        return string.Join("; ", parts);
    }

    private static void Add(List<string> parts, string field, string was, string now)
    {
        if (!string.Equals(was, now, StringComparison.Ordinal))
            parts.Add($"{field}: {was} → {now}");
    }

    private static string FullName(DeliveryData d) =>
        string.Join(" ", new[] { d.LastName, d.FirstName, d.MiddleName }
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!.Trim()));
}