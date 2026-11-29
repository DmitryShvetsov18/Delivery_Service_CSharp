using System.Globalization;

namespace DeliveryService.Services;

public static class MoscowTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(3);
    public const string Label = "МСК";

    public static DateTime FromUtc(DateTime utc) =>
        DateTime.SpecifyKind(DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(Offset), DateTimeKind.Unspecified);

    public static string Format(DateTime utc) =>
        FromUtc(utc).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) + " " + Label;

    public static DateTime StartOfDayUtc(DateTime nowUtc)
    {
        var local = FromUtc(nowUtc);            
        var dayStartLocal = local.Date;        
        return DateTime.SpecifyKind(dayStartLocal - Offset, DateTimeKind.Utc);
    }
}
