using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    // UC12: quản lý xem/quản lý toàn bộ hóa đơn
    [Authorize(Policy = "ManagerOnly")]
    public class AdminBillsController : Controller
    {
        private const int PageSize = 10;

        [HttpGet]
        public IActionResult Index(DateTime? from, DateTime? to, int? userId, int? minTotal, int? maxTotal,
            string? status, string? code, int page = 1)
        {
            var bills = BillDAL.Search(from, to, userId, minTotal, maxTotal, status, code);
            int total = bills.Count;
            var pg = PaginationUtil.Normalize(page, PageSize, total);
            var paged = bills.Skip(pg.Offset).Take(pg.PageSize).ToList();
            ViewBag.From = from; ViewBag.To = to; ViewBag.UserId = userId;
            ViewBag.MinTotal = minTotal; ViewBag.MaxTotal = maxTotal;
            ViewBag.Status = status; ViewBag.Code = code;
            ViewBag.Page = pg.Page; ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize); ViewBag.Total = total;
            ViewBag.Users = UserDAL.GetAll().Select(u => new { u.Id, u.FullName }).ToList();
            return View(paged);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var bill = BillDAL.GetById(id);
            if (bill == null) return NotFound();
            ViewBag.Items = BillDetailDAL.GetInfoByBillId(id);
            ViewBag.StaffName = UserDAL.GetById(bill.UserId)?.FullName;
            if (bill.MemberId.HasValue)
                ViewBag.MemberName = MemberDAL.GetById(bill.MemberId.Value)?.FullName;
            if (bill.PromotionId.HasValue)
                ViewBag.PromoName = PromotionDAL.GetById(bill.PromotionId.Value)?.Name;
            try
            {
                ViewBag.Adjustments = BillDAL.GetAdjustments(id);
            }
            catch (Exception)
            {
                ViewBag.Adjustments = new List<BillDAL.BillAdjustmentInfo>();
                TempData["Error"] = "Không tải được lịch sử điều chỉnh thanh toán";
            }
            return View(bill);
        }

        // UC12: hủy hóa đơn (bắt buộc lý do)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int id, string reason)
        {
            var bill = BillDAL.GetById(id);
            if (bill == null) return NotFound();
            if (bill.Status == "CANCELLED")
            {
                TempData["Error"] = "Hóa đơn đã hủy trước đó";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Vui lòng nhập lý do hủy";
                return RedirectToAction(nameof(Details), new { id });
            }
            // Hủy + hoàn/thu hồi điểm hội viên trong 1 transaction
            if (!BillDAL.CancelWithPoints(id, reason.Trim()))
            {
                TempData["Error"] = "Hủy hóa đơn thất bại";
                return RedirectToAction(nameof(Details), new { id });
            }
            TempData["Msg"] = "Đã hủy hóa đơn";
            return RedirectToAction(nameof(Details), new { id });
        }

        // UC12: điều chỉnh phương thức thanh toán (bắt buộc lý do)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Adjust(int id, AdjustBillViewModel model)
        {
            var bill = BillDAL.GetById(id);
            if (bill == null) return NotFound();
            if (bill.Status != "PAID")
            {
                TempData["Error"] = "Chỉ có thể điều chỉnh phương thức thanh toán cho hóa đơn đã thanh toán";
                return RedirectToAction(nameof(Details), new { id });
            }
            var validMethods = new[] { "CASH", "TRANSFER", "CARD" };
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.PaymentMethod) || !validMethods.Contains(model.PaymentMethod))
            {
                TempData["Error"] = "Vui lòng chọn phương thức hợp lệ và nhập lý do";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (model.PaymentMethod == "CASH" && (!model.CashReceived.HasValue || model.CashReceived.Value < bill.Total))
            {
                TempData["Error"] = "Tiền khách đưa phải lớn hơn hoặc bằng tổng tiền hóa đơn";
                return RedirectToAction(nameof(Details), new { id });
            }
            int? cashReceived = model.PaymentMethod == "CASH" ? model.CashReceived : null;
            if (!BillDAL.AdjustPaymentMethod(id, model.PaymentMethod, cashReceived, model.Reason.Trim(), AuthUtil.UserId(User), out string? err))
            {
                TempData["Error"] = err ?? "Điều chỉnh thất bại";
                return RedirectToAction(nameof(Details), new { id });
            }
            TempData["Msg"] = "Đã điều chỉnh phương thức thanh toán";
            return RedirectToAction(nameof(Details), new { id });
        }

    }
}
