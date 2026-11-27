namespace DeliveryService.Web;
public class TrackingRateLimitOptions
{
    public const string SectionName = "Tracking:RateLimit";

    public const string PolicyName = "tracking";

    public int PermitLimit { get; set; } = 10;
    public int WindowSeconds { get; set; } = 60;
}