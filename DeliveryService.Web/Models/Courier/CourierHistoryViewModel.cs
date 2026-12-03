using DeliveryService.Domain.Models.Statuses;

namespace DeliveryService.Web.Models;

public record HistoryRow(
    long Id,
    string ExternalNumber,
    string DeliveryAddress,
    OrderStatus Status,
    DateTime? AssignedAtUtc,
    DateTime CompletedAtUtc)
{
    public string StatusTitle => Status == OrderStatus.Delivered ? "Доставлен" : "Отменён";

    public string DurationText => AssignedAtUtc is { } assigned ? Format(CompletedAtUtc - assigned) : "—";

    private static string Format(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 1
            ? $"{(int)t.TotalHours} ч {t.Minutes:00} мин"
            : $"{t.Minutes} мин";
    }
}

public record CourierHistoryViewModel(IReadOnlyList<HistoryRow> Rows, int Page, int TotalPages, int Total);