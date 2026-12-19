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
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserDAL _userDal;

        public ProfileController(UserDAL userDal)
        {
            _userDal = userDal;
        }

        private UserDAL? CurrentUser() => UserDAL.GetById(AuthUtil.UserId(User));

        // UC04: thông tin cá nhân
        [HttpGet]
        public IActionResult Edit()
        {
            var u = CurrentUser();
            if (u == null) return RedirectToAction("Login", "Login");
            return View(new ProfileViewModel { Id = u.Id, FullName = u.FullName ?? "", Phone = u.Phone ?? "", Email = u.Email ?? "" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileViewModel model)
        {
            var u = CurrentUser();
            if (u == null) return RedirectToAction("Login", "Login");
            model.Id = u.Id;
            model.FullName = (model.FullName ?? "").Trim();
            model.Phone = (model.Phone ?? "").Trim();
            model.Email = (model.Email ?? "").Trim();
            ModelState.Clear();
            if (!TryValidateModel(model)) return View(model);
            if (UserDAL.ExistsEmail(model.Email, u.Id))
            {
                ModelState.AddModelError("Email", "Email đã được tài khoản khác sử dụng");
                return View(model);
            }
            if (UserDAL.ExistsPhone(model.Phone, u.Id))
            {
                ModelState.AddModelError("Phone", "Số điện thoại đã được tài khoản khác sử dụng");
                return View(model);
            }
            try
            {
                if (!u.UpdateProfile(model.FullName, model.Phone, model.Email))
                {
                    TempData["Error"] = "Cập nhật thất bại";
                    return View(model);
                }
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                ModelState.AddModelError("", "Email hoặc số điện thoại đã tồn tại");
                return View(model);
            }

            // Đăng nhập lại để cập nhật claim Name
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
                new Claim(ClaimTypes.Name, model.FullName.Trim()),
                new Claim(ClaimTypes.Email, model.Email.Trim()),
                new Claim(ClaimTypes.Role, u.Role ? "Manager" : "Employee")
            };
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
            TempData["Msg"] = "Cập nhật thông tin thành công";
            return RedirectToAction("Index", "Home");
        }

        // UC03: đổi mật khẩu
        [HttpGet]
        public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var u = CurrentUser();
            if (u == null) return RedirectToAction("Login", "Login");
            if (!AuthUtil.VerifyPassword(model.CurrentPassword, u.Password ?? ""))
            {
                ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không đúng");
                return View(model);
            }
            if (model.NewPassword == model.CurrentPassword)
            {
                ModelState.AddModelError("NewPassword", "Mật khẩu mới không được trùng mật khẩu cũ");
                return View(model);
            }
            if (!UserDAL.ChangePassword(u.Id, AuthUtil.HashPassword(model.NewPassword)))
            {
                TempData["Error"] = "Đổi mật khẩu thất bại";
                return View(model);
            }
            TempData["Msg"] = "Đổi mật khẩu thành công";
            return RedirectToAction("Index", "Home");
        }
    }
}
