using DeliveryService.Domain.Models.Roles;
using System;
using System.Collections.Generic;
using System.Text;
using DeliveryService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DeliveryService.Services
{
    public class AuthService
    {
        private readonly DeliveryDbContext _db;
        public AuthService(DeliveryDbContext db) => _db = db;

        public async Task<SystemUser?> ValidateAsync(string login, string password)
        {
            var l = login.Trim().ToLower();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Login.ToLower() == l);
            if (user is null || !user.IsActive) return null;
            return BCrypt.Net.BCrypt.Verify(password, user.PasswordHash) ? user : null;
        }

        public async Task<ChangePasswordResult> ChangePasswordAsync(long userId, string currentPassword, string newPassword)
        {
            if (PasswordRules.Validate(newPassword) is not null) return ChangePasswordResult.WeakPassword;

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);
            if (user is null) return ChangePasswordResult.NotFound;

            if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
                return ChangePasswordResult.WrongCurrentPassword;
            if (currentPassword == newPassword) return ChangePasswordResult.SameAsCurrent;

            user.SetPasswordHash(BCrypt.Net.BCrypt.HashPassword(newPassword));
            await _db.SaveChangesAsync();
            return ChangePasswordResult.Changed;
        }
    }
}
