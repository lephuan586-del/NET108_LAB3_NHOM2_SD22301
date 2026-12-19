using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    // UC25: quản lý khuyến mãi (chỉ Quản lý)
    [Authorize(Policy = "ManagerOnly")]
    public class PromotionsController : Controller
    {
        // UC25: danh sách + tìm + lọc trạng thái
        [HttpGet]
        public IActionResult Index(string? keyword, bool? active)
        {
            ViewBag.Keyword = keyword; ViewBag.Active = active;
            return View(PromotionDAL.Search(keyword, active));
        }

        [HttpGet]
        public IActionResult Create() => View("Form", new PromotionFormViewModel { Active = true });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(PromotionFormViewModel model)
        {
            if (!ValidatePromo(model, 0)) return View("Form", model);
            ToEntity(model).Insert();
            TempData["Msg"] = "Thêm khuyến mãi thành công";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var p = PromotionDAL.GetById(id);
            if (p == null) return NotFound();
            return View("Form", new PromotionFormViewModel
            {
                Id = p.Id, Code = p.Code ?? "", Name = p.Name ?? "",
                DiscountType = p.DiscountType ?? "PERCENT", DiscountValue = p.DiscountValue,
                MinOrder = p.MinOrder, MaxDiscount = p.MaxDiscount,
                StartDate = p.StartDate, EndDate = p.EndDate, Active = p.Active
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(PromotionFormViewModel model)
        {
            var p = PromotionDAL.GetById(model.Id);
            if (p == null) return NotFound();
            if (!ValidatePromo(model, model.Id)) return View("Form", model);
            var e = ToEntity(model);
            e.Id = p.Id;
            e.Update();
            TempData["Msg"] = "Cập nhật khuyến mãi thành công";
            return RedirectToAction(nameof(Index));
        }

        // UC25: xóa (chỉ khi chưa dùng trong hóa đơn)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var p = PromotionDAL.GetById(id);
            if (p == null) return NotFound();
            if (PromotionDAL.UsedInBills(id))
            {
                TempData["Error"] = "Khuyến mãi đã được dùng trong hóa đơn, chỉ có thể ngừng";
                return RedirectToAction(nameof(Index));
            }
            PromotionDAL.Delete(id);
            TempData["Msg"] = "Đã xóa khuyến mãi";
            return RedirectToAction(nameof(Index));
        }

        // UC25: ngừng khuyến mãi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Deactivate(int id)
        {
            var p = PromotionDAL.GetById(id);
            if (p == null) return NotFound();
            p.Active = false;
            p.Update();
            TempData["Msg"] = "Đã ngừng khuyến mãi";
            return RedirectToAction(nameof(Index));
        }

        private bool ValidatePromo(PromotionFormViewModel m, int excludeId)
        {
            m.Code = (m.Code ?? "").Trim();
            m.Name = (m.Name ?? "").Trim();
            ModelState.Clear();
            TryValidateModel(m);
            if (string.IsNullOrWhiteSpace(m.Code) || string.IsNullOrWhiteSpace(m.Name))
            {
                ModelState.AddModelError("", "Mã và tên khuyến mãi bắt buộc");
                return false;
            }
            if (PromotionDAL.ExistsCode(m.Code, excludeId))
            {
                ModelState.AddModelError("Code", "Mã khuyến mãi đã tồn tại");
                return false;
            }
            if (m.DiscountType != "PERCENT" && m.DiscountType != "AMOUNT")
            {
                ModelState.AddModelError("DiscountType", "Loại giảm giá không hợp lệ");
                return false;
            }
            if (m.DiscountValue <= 0 || (m.DiscountType == "PERCENT" && m.DiscountValue > 100))
            {
                ModelState.AddModelError("DiscountValue", "Mức giảm không hợp lệ (PERCENT <= 100)");
                return false;
            }
            if (m.EndDate <= m.StartDate)
            {
                ModelState.AddModelError("EndDate", "Ngày kết thúc phải sau ngày bắt đầu");
                return false;
            }
            return ModelState.IsValid;
        }

        private PromotionDAL ToEntity(PromotionFormViewModel m) => new PromotionDAL
        {
            Code = m.Code.Trim(),
            Name = m.Name.Trim(),
            DiscountType = m.DiscountType,
            DiscountValue = m.DiscountValue,
            MinOrder = m.MinOrder,
            MaxDiscount = m.DiscountType == "PERCENT" ? m.MaxDiscount : null,
            StartDate = m.StartDate,
            EndDate = m.EndDate,
            Active = m.Active
        };
    }
}
