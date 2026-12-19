using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;
using System.Security.Claims;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    public class LoginController : Controller
    {
        private const int MaxLoginFails = 5;
        private static readonly TimeSpan LoginLockDuration = TimeSpan.FromMinutes(5);

        private readonly UserDAL _userDal;
        private readonly IMemoryCache _cache;

        public LoginController(UserDAL userDal, IMemoryCache cache)
        {
            _userDal = userDal;
            _cache = cache;
        }

        private static string LoginFailKey(string email, string ip) =>
            $"loginfail:{ip}:{email.Trim().ToLowerInvariant()}";

        private int RemainingLockMinutes(string key)
        {
            if (_cache.TryGetValue(key, out (int Fails, DateTimeOffset? LockedUntil) entry) &&
                entry.LockedUntil.HasValue && entry.LockedUntil.Value > DateTimeOffset.UtcNow)
                return (int)Math.Ceiling((entry.LockedUntil.Value - DateTimeOffset.UtcNow).TotalMinutes);
            return 0;
        }

        private void RegisterLoginFail(string key)
        {
            _cache.TryGetValue(key, out (int Fails, DateTimeOffset? LockedUntil) entry);
            int fails = entry.Fails + 1;
            DateTimeOffset? lockedUntil = entry.LockedUntil;
            if (fails >= MaxLoginFails)
            {
                lockedUntil = DateTimeOffset.UtcNow.Add(LoginLockDuration);
                fails = 0;
            }
            _cache.Set(key, (fails, lockedUntil), TimeSpan.FromMinutes(15));
        }

        // Trang chủ theo vai trò sau đăng nhập (cả 2 action đều tồn tại)
        private IActionResult DashboardRedirect(bool isManager)
        {
            return isManager
                ? RedirectToAction("AdminDashboard", "Home")
                : RedirectToAction("Create", "Bills");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                // Đã đăng nhập: chỉ redirect khi returnUrl là URL nội bộ hợp lệ
                if (!string.IsNullOrEmpty(returnUrl) && returnUrl != "/" && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);
                return DashboardRedirect(User.IsInRole("Manager"));
            }
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            string ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            string failKey = LoginFailKey(model.Email, ip);
            int lockMinutes = RemainingLockMinutes(failKey);
            if (lockMinutes > 0)
            {
                ModelState.AddModelError("", $"Bạn đã nhập sai quá nhiều lần, vui lòng thử lại sau {lockMinutes} phút");
                return View(model);
            }

            var user = _userDal.FindByEmail(model.Email.Trim());
            if (user == null || !AuthUtil.VerifyPassword(model.Password, user.Password ?? ""))
            {
                RegisterLoginFail(failKey);
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng");
                return View(model);
            }
            _cache.Remove(failKey);
            if (!user.Active)
            {
                ModelState.AddModelError("", "Tài khoản đã bị khóa");
                return View(model);
            }

            // Rehash mật khẩu plain text cũ thành BCrypt
            if (!(user.Password ?? "").StartsWith("$2"))
            {
                user.Password = AuthUtil.HashPassword(model.Password);
                user.Update();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName ?? ""),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim(ClaimTypes.Role, user.Role ? "Manager" : "Employee")
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : null
                });

            // ReturnUrl mặc định/rỗng -> dashboard theo vai trò; ReturnUrl cụ thể -> về đúng trang đó
            if (!string.IsNullOrEmpty(model.ReturnUrl) && model.ReturnUrl != "/" && Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl);
            return DashboardRedirect(user.Role);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Login");
        }
    }
}
