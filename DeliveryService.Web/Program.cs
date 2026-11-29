using DeliveryService.Infrastructure;
using DeliveryService.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Globalization;
using System.Threading.RateLimiting;
using DeliveryService.Web;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

var cs = Environment.GetEnvironmentVariable("DELIVERY_DB")
    ?? throw new InvalidOperationException("Не задана DELIVERY_DB");
var dataSource = DeliveryDbContext.CreateDataSource(cs);
builder.Services.AddSingleton(dataSource);
builder.Services.AddDbContext<DeliveryDbContext>(o => DeliveryDbContext.Configure(o, dataSource));

builder.Services.AddScoped<AuthService>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/Denied";
        o.Events.OnValidatePrincipal = async context =>
        {
            var active = false;
            if (long.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<DeliveryDbContext>();
                active = await db.Users.AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => u.IsActive)
                    .FirstOrDefaultAsync();
            }

            if (!active)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<AssignmentService>();
builder.Services.AddScoped<ApiKeyService>();
builder.Services.AddScoped<CourierService>();
builder.Services.AddSingleton<ExcludedCouriersStore>();
builder.Services.AddScoped<UserAdminService>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor
                             | ForwardedHeaders.XForwardedProto
                             | ForwardedHeaders.XForwardedHost;

    if (builder.Configuration.GetValue<bool>("ForwardedHeaders:TrustAnyProxy"))
    {
        options.KnownIPNetworks.Clear(); 
        options.KnownProxies.Clear();
    }
});

// Ограничение частоты запросов для публичной страницы отслеживания
builder.Services.Configure<TrackingRateLimitOptions>(
    builder.Configuration.GetSection(TrackingRateLimitOptions.SectionName));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(TrackingRateLimitOptions.PolicyName, httpContext =>
    {
        var cfg = httpContext.RequestServices.GetRequiredService<IOptions<TrackingRateLimitOptions>>().Value;
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = cfg.PermitLimit,
            Window = TimeSpan.FromSeconds(cfg.WindowSeconds),
            QueueLimit = 0   // лишний запрос не ждёт, а сразу получает 429
        });
    });

    options.OnRejected = TooManyRequestsPage.WriteAsync;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    await DbSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<DeliveryDbContext>());

app.UseForwardedHeaders();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();   // строго до UseAuthorization
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();