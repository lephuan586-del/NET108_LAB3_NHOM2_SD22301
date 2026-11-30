using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    [Authorize(Policy = "ManagerOnly")]
    public class UsersController : Controller
    {
        private readonly UserDAL _userDal;

        public UsersController(UserDAL userDal)
        {
            _userDal = userDal;
        }

        // UC11: danh sách + tìm kiếm
        [HttpGet]
        public IActionResult Index(string? keyword)
        {
            ViewBag.Keyword = keyword;
            return View(UserDAL.Search(keyword));
        }

        [HttpGet]
        public IActionResult Create() => View("Form", new UserCreateViewModel { Active = true });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(UserCreateViewModel model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            if (UserDAL.ExistsEmail(model.Email.Trim()))
                ModelState.AddModelError("Email", "Email đã tồn tại");
            if (UserDAL.ExistsPhone(model.Phone.Trim()))
                ModelState.AddModelError("Phone", "Số điện thoại đã tồn tại");
            if (!ModelState.IsValid) return View("Form", model);

            new UserDAL
            {
                Email = model.Email.Trim(),
                Password = AuthUtil.HashPassword(model.Password),
                FullName = model.FullName.Trim(),
                Phone = model.Phone.Trim(),
                Role = model.Role,
                Active = model.Active
            }.Insert();
            TempData["Msg"] = "Tạo tài khoản thành công";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var u = UserDAL.GetById(id);
            if (u == null) return NotFound();
            return View("Form", new UserEditViewModel
            {
                Id = u.Id, FullName = u.FullName ?? "", Phone = u.Phone ?? "",
                Email = u.Email ?? "", Role = u.Role, Active = u.Active
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(UserEditViewModel model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            if (UserDAL.ExistsEmail(model.Email.Trim(), model.Id))
                ModelState.AddModelError("Email", "Email đã tồn tại");
            if (UserDAL.ExistsPhone(model.Phone.Trim(), model.Id))
                ModelState.AddModelError("Phone", "Số điện thoại đã tồn tại");
            if (!ModelState.IsValid) return View("Form", model);

            var u = UserDAL.GetById(model.Id);
            if (u == null) return NotFound();
            u.FullName = model.FullName.Trim();
            u.Phone = model.Phone.Trim();
            u.Email = model.Email.Trim();
            u.Role = model.Role;
            u.Active = model.Active;
            // Update() ghi cả password cũ (đã load từ DB) nên không đổi mật khẩu
            u.Update();
            TempData["Msg"] = "Cập nhật tài khoản thành công";
            return RedirectToAction(nameof(Index));
        }

        // UC11: khóa/mở khóa (không cho tự khóa chính mình)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleActive(int id)
        {
            if (id == AuthUtil.UserId(User))
            {
                TempData["Error"] = "Không thể khóa chính tài khoản của mình";
                return RedirectToAction(nameof(Index));
            }
            var u = UserDAL.GetById(id);
            if (u == null) return NotFound();
            u.ToggleActive();
            TempData["Msg"] = u.Active ? "Đã mở khóa tài khoản" : "Đã khóa tài khoản";
            return RedirectToAction(nameof(Index));
        }
    }
}
