using DeliveryService.Domain.Models.Roles;
using DeliveryService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using DeliveryService.Domain.Models.Statuses;

namespace DeliveryService.Services;

public class UserAdminService
{
    private readonly DeliveryDbContext _db;
    public UserAdminService(DeliveryDbContext db) => _db = db;

    public async Task<CreateUserResult> CreateAsync(NewUserData data)
    {
        var errors = data.Validate();
        if (errors.Count > 0) return new(CreateUserStatus.Invalid, errors);

        var login = data.Login.Trim();
        var lower = login.ToLower();
        if (await _db.Users.AnyAsync(u => u.Login.ToLower() == lower))
            return new(CreateUserStatus.LoginTaken, ["Логин уже занят"]);

        var password = PasswordGenerator.Generate();
        var hash = BCrypt.Net.BCrypt.HashPassword(password);
        var user = BuildUser(data, login, hash);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            _db.ChangeTracker.Clear();
            return new(CreateUserStatus.LoginTaken, ["Логин уже занят"]);
        }

        return new(CreateUserStatus.Created, [], user.Id, password);
    }

    private static SystemUser BuildUser(NewUserData d, string login, string hash)
    {
        static string T(string? s) => (s ?? "").Trim();
        static string? Opt(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        return d.Role switch
        {
            UserRole.Customer => new Customer(login, hash, T(d.CompanyName), T(d.PickupAddress), T(d.ContactPhone)),

            UserRole.Courier => new Courier(login, hash, T(d.FirstName), T(d.LastName), Opt(d.MiddleName),
                T(d.ContactPhone),
                Math.Round(d.LengthCm!.Value, 1), Math.Round(d.WidthCm!.Value, 1),
                Math.Round(d.HeightCm!.Value, 1), Math.Round(d.CapacityKg!.Value, 2)),

            UserRole.Support => new SupportEmployee(login, hash, T(d.FirstName), T(d.LastName), Opt(d.MiddleName)),

            UserRole.Admin => new Admin(login, hash, T(d.FirstName), T(d.LastName), Opt(d.MiddleName)),

            _ => throw new ArgumentOutOfRangeException(nameof(d), "Неизвестная роль")
        };
    }

    public async Task<UserActionResult> BlockAsync(long userId, long actingUserId)
    {
        if (userId == actingUserId) return UserActionResult.SelfBlock;

        await using var tx = await _db.Database.BeginTransactionAsync();
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({AssignmentService.LockKey})");
        _db.ChangeTracker.Clear();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return UserActionResult.NotFound;
        if (!user.IsActive) return UserActionResult.Unchanged;

        if (user.Role == UserRole.Admin)
        {
            var otherActiveAdmins = await _db.Users.CountAsync(u =>
                u.Role == UserRole.Admin && u.IsActive && u.Id != userId);
            if (otherActiveAdmins == 0) return UserActionResult.LastAdmin;
        }

        if (user is Courier courier)
        {
            if (courier.Status == CourierStatus.Busy) return UserActionResult.CourierBusy;
            courier.EndShift();
        }

        user.Block();
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return UserActionResult.Done;
    }

    public async Task<UserActionResult> UnblockAsync(long userId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return UserActionResult.NotFound;
        if (user.IsActive) return UserActionResult.Unchanged;

        user.Unblock();
        await _db.SaveChangesAsync();
        return UserActionResult.Done;
    }

    public async Task<PasswordResetResult?> ResetPasswordAsync(long userId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return null;

        var password = PasswordGenerator.Generate();
        user.SetPasswordHash(BCrypt.Net.BCrypt.HashPassword(password));
        await _db.SaveChangesAsync();
        return new PasswordResetResult(user.Login, password);
    }
}