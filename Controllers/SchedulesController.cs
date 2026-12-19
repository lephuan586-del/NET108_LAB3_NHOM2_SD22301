using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    // UC26b: phân công ca làm việc (chỉ Quản lý)
    [Authorize(Policy = "ManagerOnly")]
    public class SchedulesController : Controller
    {
        // UC26b: xem lịch theo ngày/tuần, lọc theo ngày/nhân viên
        [HttpGet]
        public IActionResult Index(DateTime? date, int? userId)
        {
            var targetDate = date ?? DateTime.Today;
            var schedules = WorkScheduleDAL.Search(targetDate, userId);
            ViewBag.Date = targetDate;
            ViewBag.UserId = userId;
            ViewBag.Users = UserDAL.GetAll().Where(u => u.Active && !u.Role).Select(u => new { u.Id, u.FullName }).ToList();
            ViewBag.Shifts = ShiftDAL.GetAll().Where(s => s.Active).ToList();
            return View(schedules);
        }

        // UC26b: phân công mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Assign(ScheduleAssignViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Dữ liệu không hợp lệ";
                return RedirectToAction(nameof(Index), new { date = model.WorkDate });
            }
            var user = UserDAL.GetById(model.UserId);
            if (user == null || !user.Active || user.Role)
            {
                TempData["Error"] = "Chỉ phân công cho nhân viên đang hoạt động";
                return RedirectToAction(nameof(Index), new { date = model.WorkDate });
            }
            var shift = ShiftDAL.GetById(model.ShiftId);
            if (shift == null || !shift.Active)
            {
                TempData["Error"] = "Ca làm việc không tồn tại hoặc đã ngừng";
                return RedirectToAction(nameof(Index), new { date = model.WorkDate });
            }
            if (WorkScheduleDAL.Exists(model.WorkDate.Date, model.ShiftId, model.UserId))
            {
                TempData["Error"] = "Đã có phân công trùng ngày + ca + nhân viên";
                return RedirectToAction(nameof(Index), new { date = model.WorkDate });
            }
            new WorkScheduleDAL { WorkDate = model.WorkDate.Date, ShiftId = model.ShiftId, UserId = model.UserId }.Insert();
            TempData["Msg"] = "Phân công thành công";
            return RedirectToAction(nameof(Index), new { date = model.WorkDate });
        }

        // UC26b: hủy phân công
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Unassign(int id, DateTime? date)
        {
            WorkScheduleDAL.Delete(id);
            TempData["Msg"] = "Đã hủy phân công";
            return RedirectToAction(nameof(Index), new { date });
        }
    }
}
