using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;
using System.Security.Claims;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    public class LoginController : Controller
    {
        private readonly UserDAL _userDal;

        public LoginController(UserDAL userDal)
        {
            _userDal = userDal;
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

            var user = _userDal.FindByEmail(model.Email.Trim());
            if (user == null || !AuthUtil.VerifyPassword(model.Password, user.Password ?? ""))
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng");
                return View(model);
            }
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
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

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
