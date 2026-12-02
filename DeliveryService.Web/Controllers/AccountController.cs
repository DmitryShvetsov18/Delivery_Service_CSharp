using DeliveryService.Domain.Models.Roles;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using DeliveryService.Web.Models;
using DeliveryService.Services;

namespace DeliveryService.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly AuthService _auth;
        public AccountController(AuthService auth) => _auth = auth;

        [HttpGet]
        public IActionResult Login() => View(new LoginViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel m)
        {
            if (!ModelState.IsValid) return View(m);

            var user = await _auth.ValidateAsync(m.Login, m.Password);
            if (user is null)
            {
                ModelState.AddModelError("", "Неверный логин или пароль");
                return View(m);
            }

            var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Login),
            new(ClaimTypes.Role, user.Role.ToString())   // "Customer" / "Courier"
        };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return user.Role switch
            {
                UserRole.Customer => RedirectToAction("Index", "Customer"),
                UserRole.Courier => RedirectToAction("Index", "Courier"),
                _ => RedirectToAction("Index", "Support")   // "Support" и "Admin"
            }; ;
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        [Authorize, HttpGet]
        public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel m)
        {
            if (!ModelState.IsValid) return View(m);

            var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await _auth.ChangePasswordAsync(userId, m.CurrentPassword, m.NewPassword);

            switch (result)
            {
                case ChangePasswordResult.Changed:
                    TempData["Message"] = "Пароль изменён";
                    return RedirectToAction("Index", "Home");   

                case ChangePasswordResult.WrongCurrentPassword:
                    ModelState.AddModelError(nameof(m.CurrentPassword), "Неверный текущий пароль");
                    break;

                case ChangePasswordResult.SameAsCurrent:
                    ModelState.AddModelError(nameof(m.NewPassword), "Новый пароль совпадает с текущим");
                    break;

                case ChangePasswordResult.WeakPassword:
                    ModelState.AddModelError(nameof(m.NewPassword), PasswordRules.Validate(m.NewPassword) ?? "Недопустимый пароль");
                    break;

                default:
                    return RedirectToAction(nameof(Login));
            }
            return View(m);
        }

        public IActionResult Denied() => View();
    }
}
