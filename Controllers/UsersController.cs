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
            ViewBag.BillRelatedUserIds = UserDAL.GetBillRelatedUserIds();
            return View(UserDAL.Search(keyword));
        }

        [HttpGet]
        public IActionResult Create() => View("Form", new UserCreateViewModel { Active = true });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(UserCreateViewModel model)
        {
            model.FullName = (model.FullName ?? "").Trim();
            model.Phone = (model.Phone ?? "").Trim();
            model.Email = (model.Email ?? "").Trim();
            ModelState.Clear();
            if (!TryValidateModel(model)) return View("Form", model);
            if (UserDAL.ExistsEmail(model.Email))
                ModelState.AddModelError("Email", "Email đã tồn tại");
            if (UserDAL.ExistsPhone(model.Phone))
                ModelState.AddModelError("Phone", "Số điện thoại đã tồn tại");
            if (!ModelState.IsValid) return View("Form", model);

            try
            {
                new UserDAL
                {
                    Email = model.Email,
                    Password = AuthUtil.HashPassword(model.Password),
                    FullName = model.FullName,
                    Phone = model.Phone,
                    Role = model.Role,
                    Active = model.Active
                }.Insert();
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                ModelState.AddModelError("", "Email hoặc số điện thoại đã tồn tại");
                return View("Form", model);
            }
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
            model.FullName = (model.FullName ?? "").Trim();
            model.Phone = (model.Phone ?? "").Trim();
            model.Email = (model.Email ?? "").Trim();
            ModelState.Clear();
            if (!TryValidateModel(model)) return View("Form", model);
            if (UserDAL.ExistsEmail(model.Email, model.Id))
                ModelState.AddModelError("Email", "Email đã tồn tại");
            if (UserDAL.ExistsPhone(model.Phone, model.Id))
                ModelState.AddModelError("Phone", "Số điện thoại đã tồn tại");
            if (!ModelState.IsValid) return View("Form", model);

            var u = UserDAL.GetById(model.Id);
            if (u == null) return NotFound();

            // Không cho tự khóa / tự hạ quyền chính mình
            if (model.Id == AuthUtil.UserId(User) && (!model.Role || !model.Active))
            {
                ModelState.AddModelError("", "Không thể tự khóa hoặc tự hạ quyền tài khoản của mình");
                return View("Form", model);
            }
            // Không cho hạ quyền/khóa Quản lý cuối cùng còn hoạt động
            if (u.Role && u.Active && (!model.Role || !model.Active) && UserDAL.CountActiveManagers(model.Id) == 0)
            {
                ModelState.AddModelError("", "Không thể khóa hoặc hạ quyền Quản lý cuối cùng còn hoạt động");
                return View("Form", model);
            }

            u.FullName = model.FullName;
            u.Phone = model.Phone;
            u.Email = model.Email;
            u.Role = model.Role;
            u.Active = model.Active;
            try
            {
                u.Update();
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                ModelState.AddModelError("", "Email hoặc số điện thoại đã tồn tại");
                return View("Form", model);
            }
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
            // Không cho khóa Quản lý cuối cùng còn hoạt động
            if (u.Role && u.Active && UserDAL.CountActiveManagers(id) == 0)
            {
                TempData["Error"] = "Không thể khóa Quản lý cuối cùng còn hoạt động";
                return RedirectToAction(nameof(Index));
            }
            u.ToggleActive();
            TempData["Msg"] = u.Active ? "Đã mở khóa tài khoản" : "Đã khóa tài khoản";
            return RedirectToAction(nameof(Index));
        }

        // Xóa tài khoản nhân viên chưa gắn với hóa đơn
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var user = UserDAL.GetById(id);
            if (user == null) return NotFound();

            if (id == AuthUtil.UserId(User))
            {
                TempData["Error"] = "Không thể xóa chính tài khoản của mình";
                return RedirectToAction(nameof(Index));
            }

            if (user.Role && user.Active && UserDAL.CountActiveManagers(id) == 0)
            {
                TempData["Error"] = "Không thể xóa Quản lý cuối cùng còn hoạt động";
                return RedirectToAction(nameof(Index));
            }

            if (UserDAL.HasBills(id))
            {
                TempData["Error"] = "Không thể xóa: nhân viên này đã có hóa đơn. Bạn có thể dùng chức năng Khóa tài khoản.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                if (!UserDAL.DeleteWithSchedules(id))
                {
                    TempData["Error"] = "Không thể xóa tài khoản nhân viên";
                    return RedirectToAction(nameof(Index));
                }
                TempData["Msg"] = "Đã xóa tài khoản nhân viên";
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 547)
            {
                TempData["Error"] = "Không thể xóa: tài khoản đang được sử dụng trong dữ liệu khác";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
