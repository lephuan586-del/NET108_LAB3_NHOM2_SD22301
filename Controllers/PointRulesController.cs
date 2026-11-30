using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    // UC19: quy tắc tích điểm (chỉ Quản lý)
    [Authorize(Policy = "ManagerOnly")]
    public class PointRulesController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View(PointRuleDAL.GetCurrent());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(PointRuleDAL model)
        {
            if (model.SpendPerPoint <= 0 || model.PointValue <= 0 || model.MinRedeemPts < 0
                || model.MaxRedeemPct < 1 || model.MaxRedeemPct > 100)
            {
                TempData["Error"] = "Giá trị không hợp lệ (phải >0, % trong 1-100)";
                return RedirectToAction(nameof(Index));
            }
            var rule = PointRuleDAL.GetCurrent();
            if (rule == null) return RedirectToAction(nameof(Index));
            rule.SpendPerPoint = model.SpendPerPoint;
            rule.PointValue = model.PointValue;
            rule.MinRedeemPts = model.MinRedeemPts;
            rule.MaxRedeemPct = model.MaxRedeemPct;
            rule.UpdatedAt = DateTime.Now;
            rule.Update();
            TempData["Msg"] = "Cập nhật quy tắc tích điểm thành công";
            return RedirectToAction(nameof(Index));
        }
    }
}
