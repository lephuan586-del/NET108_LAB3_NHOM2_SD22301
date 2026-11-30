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

        // UC05: màn hình tạo phiếu bán hàng
        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Drinks = DrinkDAL.GetActiveForSale();
            ViewBag.Cards = CardDAL.GetActive();
            return View();
        }

        // UC05: lưu phiếu (PENDING) hoặc thanh toán luôn (PAID)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([FromBody] CreateBillRequest req)
        {
            var details = BuildDetails(req.Items, out string error);
            if (details == null) return BadRequest(new { ok = false, message = error });

            int total = details.Sum(d => d.Quantity * d.Price);
            var bill = new BillDAL
            {
                UserId = AuthUtil.UserId(User),
                CardId = req.CardId,
                Code = BillDAL.NextCode(),
                CreatedAt = DateTime.Now,
                Total = total,
                Status = req.PayNow ? "PAID" : "PENDING",
                Subtotal = total,
                DiscountAmount = 0,
                PointsUsed = 0,
                PointsEarned = 0,
                PaymentMethod = req.PayNow ? "CASH" : null,
                CashReceived = req.PayNow ? total : null
            };
            int id = BillDAL.CreateWithDetails(bill, details);
            if (id == 0) return BadRequest(new { ok = false, message = "Lưu phiếu thất bại" });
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
            return View();
        }

        // UC06: lưu phiếu đã sửa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, [FromBody] CreateBillRequest req)
        {
            var bill = BillDAL.GetById(id);
            if (bill == null || bill.UserId != AuthUtil.UserId(User) || bill.Status != "PENDING")
                return BadRequest(new { ok = false, message = "Phiếu không còn ở trạng thái chờ" });

            var details = BuildDetails(req.Items, out string error);
            if (details == null) return BadRequest(new { ok = false, message = error });

            int total = details.Sum(d => d.Quantity * d.Price);
            bill.CardId = req.CardId;
            bill.Total = total;
            bill.Subtotal = total;
            bill.Status = "PENDING";
            if (!BillDAL.UpdateWithDetails(bill, details))
                return BadRequest(new { ok = false, message = "Cập nhật phiếu thất bại" });
            return Ok(new { ok = true, id, total });
        }

        // Thanh toán phiếu PENDING của mình
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Pay(int id)
        {
            var bill = BillDAL.GetById(id);
            if (bill == null || bill.UserId != AuthUtil.UserId(User) || bill.Status != "PENDING")
            {
                TempData["Error"] = "Không thể thanh toán phiếu này";
                return RedirectToAction(nameof(Details), new { id });
            }
            BillDAL.UpdateStatus(id, "PAID", null, "CASH", bill.Total);
            TempData["Msg"] = "Thanh toán thành công";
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
            return View(bill);
        }

        // UC08: hóa đơn của tôi
        [HttpGet]
        public IActionResult MyBills(DateTime? from, DateTime? to, string? code, int page = 1)
        {
            var bills = BillDAL.Search(from, to, AuthUtil.UserId(User), null, null, null, code);
            int total = bills.Count;
            var paged = bills.Skip((page - 1) * PageSize).Take(PageSize).ToList();
            ViewBag.From = from; ViewBag.To = to; ViewBag.Code = code;
            ViewBag.Page = page; ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize); ViewBag.Total = total;
            return View(paged);
        }

        /// <summary>
        /// Tra giá từ DB theo drinkId, trả null nếu có món lỗi
        /// </summary>
        private List<BillDetailDAL>? BuildDetails(List<BillItemInput>? items, out string error)
        {
            error = "";
            if (items == null || items.Count == 0) { error = "Giỏ hàng trống"; return null; }
            var result = new List<BillDetailDAL>();
            foreach (var item in items)
            {
                if (item.Quantity <= 0) { error = "Số lượng phải lớn hơn 0"; return null; }
                var drink = DrinkDAL.GetById(item.DrinkId);
                if (drink == null || !drink.Active) { error = "Có món không tồn tại hoặc đã ngừng bán"; return null; }
                result.Add(new BillDetailDAL
                {
                    DrinkId = item.DrinkId,
                    Quantity = item.Quantity,
                    Price = drink.Price, // server tự tra giá, không tin client
                    Note = string.IsNullOrWhiteSpace(item.Note) ? null : item.Note.Trim()
                });
            }
            return result;
        }
    }
}
