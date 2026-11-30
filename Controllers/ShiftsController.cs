using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    // UC26a: danh mục ca làm việc (chỉ Quản lý)
    [Authorize(Policy = "ManagerOnly")]
    public class ShiftsController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.Schedules = WorkScheduleDAL.GetAll().GroupBy(w => w.ShiftId).ToDictionary(g => g.Key, g => g.Count());
            return View(ShiftDAL.GetAll());
        }

        [HttpGet]
        public IActionResult Create() => View("Form", new ShiftFormViewModel { Active = true });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ShiftFormViewModel model)
        {
            if (!ValidateShift(model, 0)) return View("Form", model);
            new ShiftDAL { Name = model.Name.Trim(), StartTime = model.StartTime, EndTime = model.EndTime, Active = model.Active }.Insert();
            TempData["Msg"] = "Thêm ca làm việc thành công";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var s = ShiftDAL.GetById(id);
            if (s == null) return NotFound();
            return View("Form", new ShiftFormViewModel { Id = s.Id, Name = s.Name ?? "", StartTime = s.StartTime, EndTime = s.EndTime, Active = s.Active });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(ShiftFormViewModel model)
        {
            if (!ValidateShift(model, model.Id)) return View("Form", model);
            var s = ShiftDAL.GetById(model.Id);
            if (s == null) return NotFound();
            s.Name = model.Name.Trim();
            s.StartTime = model.StartTime;
            s.EndTime = model.EndTime;
            s.Active = model.Active;
            s.Update();
            TempData["Msg"] = "Cập nhật ca làm việc thành công";
            return RedirectToAction(nameof(Index));
        }

        // Ngừng ca (ca đã có phân công chỉ cho ngừng, không xóa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var s = ShiftDAL.GetById(id);
            if (s == null) return NotFound();
            if (ShiftDAL.CountSchedules(id) > 0)
            {
                s.Active = false;
                s.Update();
                TempData["Msg"] = "Ca đã có phân công nên được chuyển sang ngừng";
            }
            else
            {
                ShiftDAL.Delete(id);
                TempData["Msg"] = "Đã xóa ca làm việc";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool ValidateShift(ShiftFormViewModel m, int excludeId)
        {
            if (string.IsNullOrWhiteSpace(m.Name))
            {
                ModelState.AddModelError("Name", "Tên ca bắt buộc");
                return false;
            }
            if (ShiftDAL.ExistsName(m.Name.Trim(), excludeId))
            {
                ModelState.AddModelError("Name", "Tên ca đã tồn tại");
                return false;
            }
            if (m.EndTime <= m.StartTime)
            {
                ModelState.AddModelError("EndTime", "Giờ kết thúc phải sau giờ bắt đầu");
                return false;
            }
            return ModelState.IsValid;
        }
    }
}
