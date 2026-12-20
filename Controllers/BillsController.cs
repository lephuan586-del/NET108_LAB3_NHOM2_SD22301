using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    [Authorize(Policy = "EmployeeOnly")]
    public class BillsController : Controller
    {
        private const int PageSize = 10;
        private static readonly ConcurrentDictionary<string, (DateTime At, int Id, string Code, int Total)> _recentRequests = new();
        private readonly ILogger<BillsController> _logger;

        public BillsController(ILogger<BillsController> logger)
        {
            _logger = logger;
        }

        // UC05: màn hình tạo phiếu bán hàng
        [HttpGet]
        public IActionResult Create()
        {
            ViewData["PosMode"] = true;
            ViewBag.Drinks = DrinkDAL.GetActiveForSale();
            ViewBag.Cards = CardDAL.GetActive();
            ViewBag.Categories = CategoryDAL.GetAll().Where(c => c.Active).ToList();
            return View();
        }

        // UC05: lưu phiếu (PENDING) hoặc thanh toán luôn (PAID)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([FromBody] CreateBillRequest? req)
        {
            if (req == null) return BadRequest(new { ok = false, message = "Dữ liệu JSON không hợp lệ" });
            if (!ModelState.IsValid) return BadRequest(new { ok = false, message = "Dữ liệu gửi lên không hợp lệ" });
            if (!string.IsNullOrWhiteSpace(req.RequestId))
            {
                // Dọn entry cũ hơn 5 phút
                var cutoff = DateTime.UtcNow.AddMinutes(-5);
                foreach (var k in _recentRequests.Keys)
                    if (_recentRequests.TryGetValue(k, out var v) && v.At < cutoff)
                        _recentRequests.TryRemove(k, out _);

                string reqKey = $"{AuthUtil.UserId(User)}:{req.RequestId.Trim()}";
                if (_recentRequests.TryGetValue(reqKey, out var cached))
                    return Ok(new { ok = true, id = cached.Id, code = cached.Code, total = cached.Total, duplicate = true });
            }

            var details = BuildDetails(req.Items, out string error);
            if (details == null) return BadRequest(new { ok = false, message = error });

            if (!TryComputeSubtotal(details, out int subtotal, out string? subErr))
                return BadRequest(new { ok = false, message = subErr });

            // Hội viên (nếu có): phải active
            MemberDAL? member = null;
            if (req.MemberId.HasValue)
            {
                member = MemberDAL.GetById(req.MemberId.Value);
                if (member == null || !member.Active)
                    return BadRequest(new { ok = false, message = "Hội viên không tồn tại hoặc đã bị khóa" });
            }

            // Khuyến mãi tốt nhất (server-side)
            var promoResult = PromotionDAL.GetBestForOrder(subtotal);
            int discount = promoResult?.Discount ?? 0;
            int? promoId = promoResult?.Promo.Id;

            // Điểm dùng (chỉ hội viên active)
            if (!ValidateAndComputePoints(member, req.PointsUsed, subtotal - discount, out int pointsUsed, out int pointValue, out string? ptErr))
                return BadRequest(new { ok = false, message = ptErr });

            int total = subtotal - discount - pointsUsed * pointValue;
            if (total < 0) return BadRequest(new { ok = false, message = "Tổng tiền không hợp lệ" });

            // Thẻ bàn (nếu có): phải tồn tại và đang hoạt động
            if (req.CardId.HasValue)
            {
                var card = CardDAL.GetById(req.CardId.Value);
                if (card == null || !card.Status)
                    return BadRequest(new { ok = false, message = "Thẻ bàn không tồn tại hoặc đã ngừng sử dụng" });
            }

            // Thanh toán ngay: validate phương thức
            string? payMethod = null; int? cashReceived = null;
            if (req.PayNow)
            {
                var payErr = ValidatePayment(req, total, out payMethod, out cashReceived);
                if (payErr != null) return BadRequest(new { ok = false, message = payErr });
            }

            var bill = new BillDAL
            {
                UserId = AuthUtil.UserId(User),
                CardId = req.CardId,
                Code = "",
                CreatedAt = DateTime.Now,
                Total = total,
                Status = req.PayNow ? "PAID" : "PENDING",
                Subtotal = subtotal,
                DiscountAmount = discount,
                PointsUsed = pointsUsed,
                PointsEarned = 0, // tính trong transaction khi PAID
                PaymentMethod = payMethod,
                CashReceived = cashReceived,
                MemberId = member?.Id,
                PromotionId = promoId
            };
            int id = BillDAL.CreateWithDetails(bill, details, out string? createErr);
            if (id == 0)
            {
                _logger.LogWarning("Create bill failed for user {UserId}, reason={Reason}", AuthUtil.UserId(User), createErr);
                string errMsg = createErr switch
                {
                    "POINTS" => "Điểm hội viên không đủ, vui lòng kiểm tra lại",
                    "MEMBER" => "Hội viên không hợp lệ hoặc đã bị khóa",
                    "DUPLICATE" => "Hệ thống đang bận khi cấp mã hóa đơn, vui lòng thử lại",
                    _ => "Lưu phiếu thất bại, vui lòng thử lại"
                };
                return BadRequest(new { ok = false, message = errMsg });
            }
            if (!string.IsNullOrWhiteSpace(req.RequestId))
            {
                string reqKey = $"{AuthUtil.UserId(User)}:{req.RequestId.Trim()}";
                _recentRequests[reqKey] = (DateTime.UtcNow, id, bill.Code ?? "", total);
            }
            return Ok(new { ok = true, id, code = bill.Code, total });
        }

        // UC06: màn hình sửa phiếu PENDING của mình
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var bill = BillDAL.GetById(id);
            if (bill == null || bill.UserId != AuthUtil.UserId(User) || bill.Status != "PENDING")
            {
                TempData["Error"] = "Không thể sửa phiếu này";
                return RedirectToAction(nameof(MyBills));
            }
            ViewBag.Bill = bill;
            ViewBag.Items = BillDetailDAL.GetInfoByBillId(id);
            ViewBag.Drinks = DrinkDAL.GetActiveForSale();
            ViewBag.Cards = CardDAL.GetActive();
            ViewBag.Categories = CategoryDAL.GetAll().Where(c => c.Active).ToList();
            ViewData["PosMode"] = true;
            return View();
        }

        // UC06: lưu phiếu đã sửa (tính lại toàn bộ subtotal, khuyến mãi, điểm, tổng tiền)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, [FromBody] CreateBillRequest? req)
        {
            if (req == null) return BadRequest(new { ok = false, message = "Dữ liệu JSON không hợp lệ" });
            if (!ModelState.IsValid) return BadRequest(new { ok = false, message = "Dữ liệu gửi lên không hợp lệ" });
            var bill = BillDAL.GetById(id);
            if (bill == null || bill.UserId != AuthUtil.UserId(User) || bill.Status != "PENDING")
                return BadRequest(new { ok = false, message = "Phiếu không còn ở trạng thái chờ" });

            var details = BuildDetails(req.Items, out string error);
            if (details == null) return BadRequest(new { ok = false, message = error });

            MemberDAL? member = null;
            if (req.MemberId.HasValue)
            {
                member = MemberDAL.GetById(req.MemberId.Value);
                if (member == null || !member.Active)
                    return BadRequest(new { ok = false, message = "Hội viên không tồn tại hoặc đã bị khóa" });
            }

            if (!TryComputeSubtotal(details, out int subtotal, out string? subErr))
                return BadRequest(new { ok = false, message = subErr });
            var promoResult = PromotionDAL.GetBestForOrder(subtotal);
            int discount = promoResult?.Discount ?? 0;

            if (!ValidateAndComputePoints(member, req.PointsUsed, subtotal - discount, out int pointsUsed, out int pointValue, out string? ptErr))
                return BadRequest(new { ok = false, message = ptErr });

            int total = checked(subtotal - discount - pointsUsed * pointValue);
            if (total < 0) return BadRequest(new { ok = false, message = "Tổng tiền không hợp lệ" });

            if (req.CardId.HasValue)
            {
                var card = CardDAL.GetById(req.CardId.Value);
                if (card == null || (!card.Status && bill.CardId != req.CardId.Value))
                    return BadRequest(new { ok = false, message = "Thẻ bàn không tồn tại hoặc đã ngừng sử dụng" });
            }

            bill.CardId = req.CardId;
            bill.MemberId = member?.Id;
            bill.PromotionId = promoResult?.Promo.Id;
            bill.Total = total;
            bill.Subtotal = subtotal;
            bill.DiscountAmount = discount;
            bill.PointsUsed = pointsUsed;
            bill.PointsEarned = 0;
            bill.Status = "PENDING";
            if (!BillDAL.UpdateWithDetails(bill, details))
                return BadRequest(new { ok = false, message = "Cập nhật phiếu thất bại (phiếu có thể đã thay đổi trạng thái)" });
            TempData["Msg"] = $"Đã cập nhật phiếu {bill.Code}";
            return Ok(new { ok = true, id, code = bill.Code, total, redirectUrl = Url.Action(nameof(MyBills)) });
        }

        private static bool ValidateAndComputePoints(MemberDAL? member, int requestedPoints, int afterDiscount,
            out int pointsUsed, out int pointValue, out string? error)
        {
            pointsUsed = 0;
            error = null;
            var rule = PointRuleDAL.GetCurrent();
            pointValue = rule?.PointValue ?? 0;
            if (requestedPoints < 0)
            {
                error = "Số điểm sử dụng không hợp lệ";
                return false;
            }
            if (requestedPoints == 0) return true;
            if (member == null)
            {
                error = "Vui lòng chọn hội viên để sử dụng điểm";
                return false;
            }
            if (rule == null)
            {
                error = "Chưa cấu hình quy tắc điểm";
                return false;
            }
            if (requestedPoints < rule.MinRedeemPts)
            {
                error = $"Điểm dùng tối thiểu {rule.MinRedeemPts} điểm";
                return false;
            }
            if (requestedPoints > member.Points)
            {
                error = "Số điểm vượt quá điểm hiện có";
                return false;
            }
            long maxByPct = (long)afterDiscount * rule.MaxRedeemPct / 100;
            long ptsVal = (long)requestedPoints * rule.PointValue;
            if (ptsVal > maxByPct || ptsVal > afterDiscount)
            {
                error = $"Điểm dùng vượt quá {rule.MaxRedeemPct}% giá trị đơn";
                return false;
            }
            pointsUsed = requestedPoints;
            return true;
        }

        // UC24: thanh toán phiếu PENDING (modal chọn phương thức)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Pay(int id, string? paymentMethod, int? cashReceived, bool confirmReceived)
        {
            var bill = BillDAL.GetById(id);
            if (bill == null || bill.UserId != AuthUtil.UserId(User))
            {
                TempData["Error"] = "Không tìm thấy phiếu";
                return RedirectToAction(nameof(MyBills));
            }
            if (bill.Status != "PENDING")
            {
                TempData["Error"] = "Phiếu không ở trạng thái chờ thanh toán";
                return RedirectToAction(nameof(Details), new { id });
            }
            var req = new CreateBillRequest
            {
                PaymentMethod = paymentMethod,
                CashReceived = cashReceived,
                ConfirmReceived = confirmReceived
            };
            var err = ValidatePayment(req, bill.Total, out string? method, out int? cash);
            if (err != null)
            {
                TempData["Error"] = err;
                return RedirectToAction(nameof(Details), new { id });
            }
            string result = BillDAL.CompletePayment(id, method!, cash);
            if (result == "OK")
            {
                TempData["Msg"] = "Thanh toán thành công";
            }
            else
            {
                TempData["Error"] = result switch
                {
                    "POINTS" => "Điểm hội viên không đủ, không thể thanh toán",
                    "STATUS" => "Hóa đơn đã được thanh toán hoặc đã bị hủy",
                    "MEMBER" => "Hội viên không hợp lệ hoặc đã bị khóa",
                    _ => "Thanh toán thất bại"
                };
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // UC07: chi tiết phiếu (chỉ phiếu của mình)
        [HttpGet]
        public IActionResult Details(int id)
        {
            var bill = BillDAL.GetById(id);
            if (bill == null || bill.UserId != AuthUtil.UserId(User))
            {
                TempData["Error"] = "Không tìm thấy phiếu";
                return RedirectToAction(nameof(MyBills));
            }
            ViewBag.Bill = bill;
            ViewBag.Items = BillDetailDAL.GetInfoByBillId(id);
            var staff = UserDAL.GetById(bill.UserId);
            ViewBag.StaffName = staff?.FullName;
            if (bill.MemberId.HasValue)
                ViewBag.MemberName = MemberDAL.GetById(bill.MemberId.Value)?.FullName;
            if (bill.PromotionId.HasValue)
                ViewBag.PromoName = PromotionDAL.GetById(bill.PromotionId.Value)?.Name;
            return View(bill);
        }

        // Xem trước tổng tiền cho màn hình POS (không lưu)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Preview([FromBody] CreateBillRequest? req)
        {
            if (req == null) return BadRequest(new { ok = false, message = "Dữ liệu JSON không hợp lệ" });
            if (!ModelState.IsValid) return BadRequest(new { ok = false, message = "Dữ liệu gửi lên không hợp lệ" });
            var details = BuildDetails(req.Items, out string error);
            if (details == null) return BadRequest(new { ok = false, message = error });

            if (!TryComputeSubtotal(details, out int subtotal, out string? subErr))
                return BadRequest(new { ok = false, message = subErr });

            MemberDAL? member = null;
            if (req.MemberId.HasValue)
            {
                member = MemberDAL.GetById(req.MemberId.Value);
                if (member == null || !member.Active)
                    return BadRequest(new { ok = false, message = "Hội viên không tồn tại hoặc đã bị khóa" });
            }

            var promoResult = PromotionDAL.GetBestForOrder(subtotal);
            int discount = promoResult?.Discount ?? 0;

            var rule = PointRuleDAL.GetCurrent();
            int pointsUsed = 0;
            string? pointError = null;
            int maxPoints = 0;
            if (member != null && rule != null && rule.PointValue > 0)
            {
                int byPct = (int)((long)(subtotal - discount) * rule.MaxRedeemPct / 100 / rule.PointValue);
                maxPoints = Math.Max(0, Math.Min(member.Points, byPct));
            }
            if (req.PointsUsed < 0)
            {
                pointError = "Số điểm sử dụng không hợp lệ";
            }
            else if (member != null && req.PointsUsed > 0)
            {
                if (rule == null) pointError = "Chưa cấu hình quy tắc điểm";
                else if (req.PointsUsed < rule.MinRedeemPts) pointError = $"Điểm dùng tối thiểu {rule.MinRedeemPts} điểm";
                else if (req.PointsUsed > member.Points) pointError = "Số điểm vượt quá điểm hiện có";
                else if ((long)req.PointsUsed * rule.PointValue > (long)(subtotal - discount) * rule.MaxRedeemPct / 100)
                    pointError = $"Điểm dùng vượt quá {rule.MaxRedeemPct}% giá trị đơn";
                else pointsUsed = req.PointsUsed;
            }

            int pointValue = rule?.PointValue ?? 0;
            int total = Math.Max(0, subtotal - discount - pointsUsed * pointValue);
            return Ok(new
            {
                ok = true,
                subtotal,
                discount,
                promoId = promoResult?.Promo.Id,
                promoName = promoResult?.Promo.Name,
                pointsUsed,
                pointsValue = pointsUsed * pointValue,
                maxPoints,
                pointError,
                total
            });
        }

        // JSON danh sách phiếu PENDING của tôi (drawer POS)
        [HttpGet]
        public IActionResult PendingJson()
        {
            var bills = BillDAL.Search(null, null, AuthUtil.UserId(User), null, null, "PENDING", null);
            return Json(new
            {
                items = bills.Take(20).Select(b => new
                {
                    b.Id, b.Code, b.Total, status = b.Status,
                    time = b.CreatedAt.ToString("HH:mm dd/MM"),
                    count = BillDetailDAL.GetByBillId(b.Id).Sum(d => d.Quantity)
                })
            });
        }

        // JSON hóa đơn của tôi hôm nay (drawer POS)
        [HttpGet]
        public IActionResult TodayJson()
        {
            var today = DateTime.Today;
            var bills = BillDAL.Search(today, null, AuthUtil.UserId(User), null, null, null, null);
            return Json(new
            {
                items = bills.Take(20).Select(b => new
                {
                    b.Id, b.Code, b.Total, status = b.Status,
                    time = b.CreatedAt.ToString("HH:mm"),
                    count = BillDetailDAL.GetByBillId(b.Id).Sum(d => d.Quantity)
                })
            });
        }

        // UC08: hóa đơn của tôi
        [HttpGet]
        public IActionResult MyBills(DateTime? from, DateTime? to, string? code, string? status, int page = 1)
        {
            var bills = BillDAL.Search(from, to, AuthUtil.UserId(User), null, null, status, code);
            int total = bills.Count;
            var pg = PaginationUtil.Normalize(page, PageSize, total);
            var paged = bills.Skip(pg.Offset).Take(pg.PageSize).ToList();
            ViewBag.From = from; ViewBag.To = to; ViewBag.Code = code; ViewBag.Status = status;
            ViewBag.Page = pg.Page; ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize); ViewBag.Total = total;
            return View(paged);
        }

        /// <summary>
        /// Tra giá + tùy chọn đường/đá từ DB, trả null nếu có món lỗi
        /// </summary>
        private static bool TryComputeSubtotal(List<BillDetailDAL> details, out int subtotal, out string? error)
        {
            subtotal = 0;
            error = null;
            long sum = 0;
            foreach (var d in details)
                sum += (long)d.Quantity * d.Price;
            if (sum <= 0 || sum > PosLimits.MaxBillTotal)
            {
                error = $"Tổng tiền đơn hàng phải từ 1 đến {PosLimits.MaxBillTotal:N0}đ";
                return false;
            }
            subtotal = checked((int)sum);
            return true;
        }

        private List<BillDetailDAL>? BuildDetails(List<BillItemInput>? items, out string error)
        {
            error = "";
            if (items == null || items.Count == 0) { error = "Giỏ hàng trống"; return null; }
            if (items.Count > PosLimits.MaxLinesPerBill)
            {
                error = $"Số dòng món trong một phiếu tối đa {PosLimits.MaxLinesPerBill}";
                return null;
            }
            var validSugar = new[] { 0, 30, 50, 70, 100 };
            var validIce = new[] { "NONE", "LESS", "NORMAL", "MORE" };
            var result = new List<BillDetailDAL>();
            long totalQty = 0;
            foreach (var item in items)
            {
                if (item.Quantity < PosLimits.MinQtyPerLine || item.Quantity > PosLimits.MaxQtyPerLine)
                {
                    error = $"Số lượng mỗi món phải từ {PosLimits.MinQtyPerLine} đến {PosLimits.MaxQtyPerLine}";
                    return null;
                }
                totalQty += item.Quantity;
                if (totalQty > PosLimits.MaxTotalQtyPerBill)
                {
                    error = $"Tổng số lượng món trong một phiếu tối đa {PosLimits.MaxTotalQtyPerBill}";
                    return null;
                }
                var drink = DrinkDAL.GetById(item.DrinkId);
                if (drink == null || !drink.Active) { error = "Có món không tồn tại hoặc đã ngừng bán"; return null; }
                var cat = CategoryDAL.GetById(drink.CategoryId);
                if (cat == null || !cat.Active) { error = "Có món thuộc danh mục đã ngừng kinh doanh"; return null; }
                result.Add(new BillDetailDAL
                {
                    DrinkId = item.DrinkId,
                    Quantity = item.Quantity,
                    Price = drink.Price, // server tự tra giá, không tin client
                    Note = string.IsNullOrWhiteSpace(item.Note) ? null : item.Note.Trim(),
                    SugarLevel = item.SugarLevel.HasValue && validSugar.Contains(item.SugarLevel.Value) ? item.SugarLevel : 100,
                    IceLevel = item.IceLevel != null && validIce.Contains(item.IceLevel) ? item.IceLevel : "NORMAL"
                });
            }
            return result;
        }

        /// <summary>
        /// Validate phương thức thanh toán. Trả về thông báo lỗi hoặc null.
        /// </summary>
        private string? ValidatePayment(CreateBillRequest req, int total, out string? method, out int? cash)
        {
            method = req.PaymentMethod;
            cash = req.CashReceived;
            if (string.IsNullOrEmpty(method) || !new[] { "CASH", "TRANSFER", "CARD" }.Contains(method))
                return "Vui lòng chọn phương thức thanh toán";
            if (method == "CASH")
            {
                if (!req.CashReceived.HasValue || req.CashReceived < total)
                    return "Tiền khách đưa phải lớn hơn hoặc bằng tổng tiền";
            }
            else if (!req.ConfirmReceived)
            {
                return "Vui lòng xác nhận đã nhận tiền";
            }
            return null;
        }
    }
}
