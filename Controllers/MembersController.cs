using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    public class MembersController : Controller
    {
        private const int PageSize = 10;
        private readonly MemberDAL _memberDal;

        public MembersController(MemberDAL memberDal)
        {
            _memberDal = memberDal;
        }

        // UC14: tra cứu hội viên (SĐT hoặc mã HV)
        [HttpGet]
        [Authorize]
        public IActionResult Lookup(string? key)
        {
            ViewBag.Key = key;
            if (!string.IsNullOrWhiteSpace(key))
            {
                var m = FindMember(key.Trim());
                ViewBag.Member = m;
                ViewBag.Error = m == null ? "Không tìm thấy hội viên" : null;
            }
            return View();
        }

        // UC14: endpoint JSON dùng cho trang tạo phiếu
        [HttpGet]
        [Authorize]
        public IActionResult LookupJson(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return Json(new { ok = false, message = "Vui lòng nhập SĐT hoặc mã hội viên" });
            var m = FindMember(key.Trim());
            if (m == null)
                return Json(new { ok = false, message = "Không tìm thấy hội viên" });
            if (!m.Active)
                return Json(new { ok = false, locked = true, message = "Hội viên đã bị khóa, không thể gắn vào phiếu" });
            return Json(new
            {
                ok = true,
                member = new { m.Id, m.Code, m.FullName, m.Phone, m.Points }
            });
        }

        private static MemberDAL? FindMember(string key)
        {
            // SĐT: 10 chữ số; còn lại coi là mã HV
            if (System.Text.RegularExpressions.Regex.IsMatch(key, @"^\d{10}$"))
                return MemberDAL.GetByPhone(key);
            return MemberDAL.GetByCode(key.ToUpper());
        }

        // UC15: đăng ký hội viên
        [HttpGet]
        [Authorize]
        public IActionResult Register() => View(new MemberRegisterViewModel());

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult Register(MemberRegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            if (MemberDAL.ExistsPhone(model.Phone.Trim()))
            {
                ModelState.AddModelError("Phone", "Số điện thoại đã được đăng ký");
                return View(model);
            }
            var m = new MemberDAL
            {
                FullName = model.FullName.Trim(),
                Phone = model.Phone.Trim(),
                Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
                Birthday = model.Birthday,
                Points = 0,
                TotalSpent = 0,
                JoinedAt = DateTime.Now,
                ConsentAt = DateTime.Now,
                Active = true
            };
            int newId = MemberDAL.InsertWithGeneratedCode(m, out string? insErr);
            if (newId == 0)
            {
                if (insErr == "PHONE")
                    ModelState.AddModelError("Phone", "Số điện thoại đã được đăng ký");
                else if (insErr == "DUP")
                    ModelState.AddModelError("", "Hệ thống đang bận, vui lòng thử lại");
                else
                    ModelState.AddModelError("", "Đăng ký thất bại, vui lòng thử lại");
                return View(model);
            }
            TempData["Msg"] = $"Đăng ký thành công, mã hội viên: {m.Code}";
            return RedirectToAction(nameof(Lookup), new { key = m.Phone });
        }

        // UC16: sửa thông tin hội viên
        [HttpGet]
        [Authorize]
        public IActionResult Edit(int id)
        {
            var m = MemberDAL.GetById(id);
            if (m == null) return NotFound();
            if (m.FullName == "Hội viên đã ẩn danh")
            {
                TempData["Error"] = "Không thể sửa hội viên đã ẩn danh";
                return RedirectToAction(nameof(Lookup));
            }
            return View(new MemberEditViewModel
            {
                Id = m.Id, FullName = m.FullName ?? "", Phone = m.Phone ?? "",
                Email = m.Email, Birthday = m.Birthday
            });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(MemberEditViewModel model)
        {
            var m = MemberDAL.GetById(model.Id);
            if (m == null) return NotFound();
            if (m.FullName == "Hội viên đã ẩn danh")
            {
                TempData["Error"] = "Không thể sửa hội viên đã ẩn danh";
                return RedirectToAction(nameof(Lookup));
            }
            if (!ModelState.IsValid) return View(model);
            if (MemberDAL.ExistsPhone(model.Phone.Trim(), model.Id))
            {
                ModelState.AddModelError("Phone", "Số điện thoại đã được hội viên khác sử dụng");
                return View(model);
            }
            m.FullName = model.FullName.Trim();
            m.Phone = model.Phone.Trim();
            m.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
            m.Birthday = model.Birthday;
            m.Update();
            TempData["Msg"] = "Cập nhật hội viên thành công";
            return RedirectToAction(nameof(Lookup), new { key = m.Phone });
        }

        // UC17: lịch sử hóa đơn + biến động điểm (chỉ Quản lý — nhân viên không xem lịch sử hóa đơn hội viên)
        [HttpGet]
        [Authorize(Policy = "ManagerOnly")]
        public IActionResult History(int id, DateTime? from, DateTime? to, string? returnUrl)
        {
            var m = MemberDAL.GetById(id);
            if (m == null) return NotFound();
            string? validReturnUrl = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            if (from.HasValue && to.HasValue && from > to)
            {
                TempData["Error"] = "Từ ngày không được lớn hơn đến ngày";
                return RedirectToAction(nameof(History), new { id, returnUrl = validReturnUrl });
            }
            ViewBag.Member = m;
            ViewBag.From = from; ViewBag.To = to;
            ViewBag.ReturnUrl = validReturnUrl ?? $"/Members/Lookup?key={Uri.EscapeDataString(m.Phone ?? "")}";
            ViewBag.Bills = BillDAL.Search(from, to, null, null, null, null, null, false, id);
            var txs = PointTransactionDAL.GetByMemberId(id);
            ViewBag.Transactions = txs
                .Where(t => (!from.HasValue || t.CreatedAt >= from.Value) && (!to.HasValue || t.CreatedAt < to.Value.AddDays(1)))
                .OrderByDescending(t => t.CreatedAt).ToList();
            return View();
        }

        // UC17: xem chi tiết hóa đơn chỉ đọc (chỉ Quản lý)
        [HttpGet]
        [Authorize(Policy = "ManagerOnly")]
        public IActionResult BillDetails(int id)
        {
            var bill = BillDAL.GetById(id);
            if (bill == null) return NotFound();
            ViewBag.Items = BillDetailDAL.GetInfoByBillId(id);
            ViewBag.StaffName = UserDAL.GetById(bill.UserId)?.FullName;
            return View(bill);
        }

        // UC18: quản lý danh sách hội viên
        [HttpGet]
        [Authorize(Policy = "ManagerOnly")]
        public IActionResult Index(string? keyword, bool? active, int page = 1)
        {
            var (items, total) = MemberDAL.Search(keyword, active, page, PageSize);
            var pg = Utils.PaginationUtil.Normalize(page, PageSize, total);
            ViewBag.Keyword = keyword; ViewBag.Active = active;
            ViewBag.Page = pg.Page; ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize);
            return View(items);
        }

        [HttpPost]
        [Authorize(Policy = "ManagerOnly")]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var m = MemberDAL.GetById(id);
            if (m == null) return NotFound();
            if (BillDAL.CountByMember(id) > 0)
            {
                TempData["Error"] = "Không thể xóa hội viên đã có hóa đơn; vui lòng dùng chức năng khóa tài khoản";
                return RedirectToAction(nameof(Index));
            }
            try
            {
                MemberDAL.Delete(id);
                TempData["Msg"] = "Đã xóa hội viên";
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 547)
            {
                TempData["Error"] = "Không thể xóa hội viên đang được tham chiếu trong dữ liệu giao dịch";
            }
            return RedirectToAction(nameof(Index));
        }

        // UC18: khóa/mở khóa
        [HttpPost]
        [Authorize(Policy = "ManagerOnly")]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleActive(int id)
        {
            var m = MemberDAL.GetById(id);
            if (m == null) return NotFound();

            if (!m.Active && m.IsAnonymized)
            {
                if (!MemberDAL.Restore(id, out string? errorMsg))
                {
                    TempData["Error"] = errorMsg ?? "Không thể khôi phục thông tin hội viên";
                    return RedirectToAction(nameof(Index));
                }
                MemberDAL.SetActive(id, true);
                TempData["Msg"] = "Đã mở khóa và khôi phục thông tin hội viên";
                return RedirectToAction(nameof(Index));
            }

            m.Active = !m.Active;
            m.Update();
            TempData["Msg"] = m.Active ? "Đã mở khóa hội viên" : "Đã khóa hội viên";
            return RedirectToAction(nameof(Index));
        }

        // UC18: điều chỉnh điểm (bắt buộc lý do, không để <0)
        [HttpPost]
        [Authorize(Policy = "ManagerOnly")]
        [ValidateAntiForgeryToken]
        public IActionResult AdjustPoints(PointAdjustViewModel model)
        {
            var m = MemberDAL.GetById(model.MemberId);
            if (m == null) return NotFound();
            if (!m.Active || m.FullName == "Hội viên đã ẩn danh")
            {
                TempData["Error"] = "Không thể điều chỉnh điểm cho hội viên đã khóa hoặc ẩn danh";
                return RedirectToAction(nameof(Index));
            }
            if (model.Points == 0 || string.IsNullOrWhiteSpace(model.Reason))
            {
                TempData["Error"] = "Số điểm phải khác 0 và phải nhập lý do";
                return RedirectToAction(nameof(Index));
            }
            if (!MemberDAL.AdjustPointsWithTransaction(m.Id, model.Points, model.Reason.Trim()))
            {
                TempData["Error"] = "Điểm không đủ để trừ";
                return RedirectToAction(nameof(Index));
            }
            TempData["Msg"] = "Điều chỉnh điểm thành công";
            return RedirectToAction(nameof(Index));
        }

        // UC18: ẩn danh hóa (xác nhận bắt buộc, không khôi phục)
        [HttpPost]
        [Authorize(Policy = "ManagerOnly")]
        [ValidateAntiForgeryToken]
        public IActionResult Anonymize(int id, bool confirm)
        {
            var m = MemberDAL.GetById(id);
            if (m == null) return NotFound();
            if (!confirm)
            {
                TempData["Error"] = "Cần xác nhận ẩn danh hóa";
                return RedirectToAction(nameof(Index));
            }
            MemberDAL.Anonymize(id);
            TempData["Msg"] = "Đã ẩn danh hóa hội viên";
            return RedirectToAction(nameof(Index));
        }
    }
}
