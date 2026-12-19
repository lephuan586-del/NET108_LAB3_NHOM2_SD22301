using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.Utils;
using System.Text;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    // UC13: báo cáo thống kê (chỉ Quản lý)
    [Authorize(Policy = "ManagerOnly")]
    public class ReportsController : Controller
    {
        // GET: hiển thị báo cáo
        [HttpGet]
        public IActionResult Index(DateTime? from, DateTime? to)
        {
            // Chưa chọn ngày -> mặc định 30 ngày gần nhất
            if (!from.HasValue && !to.HasValue)
            {
                to = DateTime.Today;
                from = to.Value.AddDays(-29);
            }
            ViewBag.From = from; ViewBag.To = to;
            if (from.HasValue && to.HasValue && from > to)
            {
                TempData["Error"] = "Từ ngày không được lớn hơn đến ngày";
                return View();
            }
            var data = GetReportData(from, to);
            if (data == null)
            {
                TempData["Error"] = "Không có dữ liệu trong khoảng ngày đã chọn";
                return View();
            }
            ViewBag.ReportData = data;
            return View(data);
        }

        // GET: xuất CSV (UTF-8 BOM)
        [HttpGet]
        public IActionResult ExportCsv(DateTime? from, DateTime? to)
        {
            var data = GetReportData(from, to);
            if (data == null) return RedirectToAction(nameof(Index), new { from, to });

            var sb = new StringBuilder();
            sb.AppendLine("Bao cao DoMixi");
            sb.AppendLine($"Tu ngay,{from:dd/MM/yyyy};Den ngay,{to:dd/MM/yyyy}");
            sb.AppendLine();
            sb.AppendLine("Tổng doanh thu,Số hóa đơn");
            sb.AppendLine($"{data.Value.Revenue},{data.Value.BillCount}");
            sb.AppendLine();
            sb.AppendLine("Doanh thu gộp theo món (trước giảm giá & điểm),Số lượng,Doanh thu");
            foreach (var t in data.Value.TopDrinks)
                sb.AppendLine($"{t.Name},{t.Qty},{t.Revenue}");
            if (data.Value.OtherDrinksQty > 0)
                sb.AppendLine($"Các món khác,{data.Value.OtherDrinksQty},{data.Value.OtherDrinksRevenue}");
            sb.AppendLine($"Tổng doanh thu gộp,,{data.Value.GrossItemRevenue}");
            sb.AppendLine($"Giảm giá & điểm đã dùng,,-{data.Value.DiscountAndPoints}");
            sb.AppendLine($"Tổng doanh thu thực thu,,{data.Value.Revenue}");
            sb.AppendLine();
            sb.AppendLine("Nhân viên,Doanh thu");
            foreach (var s in data.Value.ByStaff)
                sb.AppendLine($"{s.Name},{s.Revenue}");

            byte[] bom = Encoding.UTF8.GetPreamble();
            byte[] body = Encoding.UTF8.GetBytes(sb.ToString());
            byte[] bytes = new byte[bom.Length + body.Length];
            bom.CopyTo(bytes, 0); body.CopyTo(bytes, bom.Length);
            return File(bytes, "text/csv", $"baocao_{from:yyyyMMdd}_{to:yyyyMMdd}.csv");
        }

        // UC20: báo cáo hội viên
        [HttpGet]
        public IActionResult MemberReport(DateTime? from, DateTime? to)
        {
            if (from.HasValue && to.HasValue && from > to)
            {
                TempData["Error"] = "Từ ngày không được lớn hơn đến ngày";
                return View();
            }
            var data = GetMemberReport(from, to);
            if (data == null)
            {
                TempData["Info"] = "Không có dữ liệu";
                return View();
            }
            ViewBag.From = from; ViewBag.To = to; ViewBag.Data = data;
            return View(data);
        }

        // UC20: xuất CSV báo cáo hội viên
        [HttpGet]
        public IActionResult MemberReportCsv(DateTime? from, DateTime? to)
        {
            var data = GetMemberReport(from, to);
            if (data == null) return RedirectToAction(nameof(MemberReport), new { from, to });
            var sb = new StringBuilder();
            var d = data.Value;
            sb.AppendLine("Bao cao hoi vien DoMixi");
            sb.AppendLine($"Hoi vien moi,{d.NewMembers}");
            sb.AppendLine($"Doanh thu hoi vien,{d.MemberRevenue}");
            sb.AppendLine($"Doanh thu khach vang lai,{d.WalkInRevenue}");
            sb.AppendLine($"Tong diem da cap,{d.PointsEarned}");
            sb.AppendLine($"Tong diem da dung,{d.PointsUsed}");
            sb.AppendLine($"Tong diem da thu hoi/dao nguoc,{d.PointsReversed}");
            sb.AppendLine();
            sb.AppendLine("Top hoi vien chi tieu nhieu");
            foreach (var t in d.TopMembers) sb.AppendLine($"{t.Name},{t.Code},{t.Spent}");
            byte[] bom = Encoding.UTF8.GetPreamble();
            byte[] body = Encoding.UTF8.GetBytes(sb.ToString());
            byte[] bytes = new byte[bom.Length + body.Length];
            bom.CopyTo(bytes, 0); body.CopyTo(bytes, bom.Length);
            return File(bytes, "text/csv", $"baocao_hv_{from:yyyyMMdd}_{to:yyyyMMdd}.csv");
        }

        private (int NewMembers, int MemberRevenue, int WalkInRevenue, int PointsEarned, int PointsUsed, int PointsReversed, List<(string Name, string Code, int Spent)> TopMembers)? GetMemberReport(DateTime? from, DateTime? to)
        {
            List<object> ps = new List<object> { (object?)from ?? DBNull.Value, (object?)to ?? DBNull.Value };
            string dw = "(@1 IS NULL OR b.created_at >= @1) AND (@2 IS NULL OR b.created_at < DATEADD(day,1,@2)) AND b.status='PAID'";
            string dtw = "(@1 IS NULL OR pt.created_at >= @1) AND (@2 IS NULL OR pt.created_at < DATEADD(day,1,@2))";

            var dt1 = DBUtil.queryDataTable($@"SELECT
                (SELECT COUNT(*) FROM members m WHERE (@1 IS NULL OR m.joined_at >= @1) AND (@2 IS NULL OR m.joined_at < DATEADD(day,1,@2))) AS new_members,
                ISNULL(SUM(CASE WHEN b.member_id IS NOT NULL THEN b.total ELSE 0 END),0) AS member_rev,
                ISNULL(SUM(CASE WHEN b.member_id IS NULL THEN b.total ELSE 0 END),0) AS walkin_rev
                FROM bills b WHERE {dw}", ps);
            var r = dt1.Rows[0];
            int newM = Convert.ToInt32(r["new_members"]), mRev = Convert.ToInt32(r["member_rev"]),
                wRev = Convert.ToInt32(r["walkin_rev"]);

            // Điểm lấy từ point_transactions: EARN + ADJUST dương = đã cấp;
            // REDEEM = đã dùng; REVERSE + ADJUST âm = đã thu hồi/đảo ngược (tách riêng để đối chiếu)
            var dtPts = DBUtil.queryDataTable($@"SELECT
                ISNULL(SUM(CASE WHEN pt.type='EARN' OR (pt.type='ADJUST' AND pt.points>0) THEN pt.points ELSE 0 END),0) AS pts_issued,
                ISNULL(SUM(CASE WHEN pt.type='REDEEM' THEN -pt.points ELSE 0 END),0) AS pts_used,
                ISNULL(SUM(CASE WHEN pt.type='REVERSE' OR (pt.type='ADJUST' AND pt.points<0) THEN -pt.points ELSE 0 END),0) AS pts_reversed
                FROM point_transactions pt WHERE {dtw}", ps);
            var pr = dtPts.Rows[0];
            int pE = Convert.ToInt32(pr["pts_issued"]), pU = Convert.ToInt32(pr["pts_used"]), pR = Convert.ToInt32(pr["pts_reversed"]);
            bool anyData = DBUtil.queryDataTable($"SELECT COUNT(*) AS c FROM bills b WHERE {dw}", ps).Rows[0]["c"] is int c && c > 0;
            if (!anyData && newM == 0 && pE == 0 && pU == 0 && pR == 0) return null;

            var dt2 = DBUtil.queryDataTable($@"SELECT TOP 5 m.full_name, m.code, SUM(b.total) AS spent
                FROM bills b JOIN members m ON m.id = b.member_id
                WHERE {dw} AND b.member_id IS NOT NULL GROUP BY m.full_name, m.code ORDER BY spent DESC", ps);
            var top = dt2.Rows.Cast<System.Data.DataRow>().Select(x =>
                (x["full_name"].ToString() ?? "", x["code"].ToString() ?? "", Convert.ToInt32(x["spent"]))).ToList();
            return (newM, mRev, wRev, pE, pU, pR, top);
        }

        private (int Revenue, int BillCount, int Cancelled, int AvgPerBill, int GrossItemRevenue, int OtherDrinksQty, int OtherDrinksRevenue, int DiscountAndPoints, List<(DateTime Day, int Revenue)> Daily, List<(string Name, int Qty, int Revenue)> TopDrinks, List<(string Name, int Revenue)> ByStaff)? GetReportData(DateTime? from, DateTime? to)
        {
            List<object> ps = new List<object>
            {
                (object?)from ?? DBNull.Value,
                (object?)to ?? DBNull.Value
            };
            string dateWhere = "(@1 IS NULL OR b.created_at >= @1) AND (@2 IS NULL OR b.created_at < DATEADD(day,1,@2)) AND b.status = 'PAID'";
            string dateWhereAll = "(@1 IS NULL OR b.created_at >= @1) AND (@2 IS NULL OR b.created_at < DATEADD(day,1,@2))";

            var dtSum = DBUtil.queryDataTable($"SELECT ISNULL(SUM(CAST(total AS BIGINT)),0) AS revenue, COUNT(*) AS cnt FROM bills b WHERE {dateWhere}", ps);
            int revenue = Convert.ToInt32(dtSum.Rows[0]["revenue"]);
            int billCount = Convert.ToInt32(dtSum.Rows[0]["cnt"]);
            if (billCount == 0) return null;

            var dtCanc = DBUtil.queryDataTable($"SELECT COUNT(*) AS c FROM bills b WHERE {dateWhereAll} AND b.status='CANCELLED'", ps);
            int cancelled = Convert.ToInt32(dtCanc.Rows[0]["c"]);
            int avg = billCount > 0 ? revenue / billCount : 0;

            // Doanh thu theo ngày trong kỳ
            var dtDay = DBUtil.queryDataTable($@"SELECT CAST(b.created_at AS date) AS d, SUM(CAST(b.total AS BIGINT)) AS rev
                FROM bills b WHERE {dateWhere} GROUP BY CAST(b.created_at AS date) ORDER BY d", ps);
            var daily = dtDay.Rows.Cast<System.Data.DataRow>().Select(r =>
                (Convert.ToDateTime(r["d"]), Convert.ToInt32(r["rev"]))).ToList();

            var dtGross = DBUtil.queryDataTable($@"SELECT ISNULL(SUM(CAST(bd.quantity AS BIGINT)),0) AS qty, ISNULL(SUM(CAST(bd.quantity AS BIGINT)*bd.price),0) AS gross
                FROM bill_details bd JOIN bills b ON b.id = bd.bill_id
                WHERE {dateWhere}", ps);
            int totalQty = Convert.ToInt32(dtGross.Rows[0]["qty"]);
            int grossItemRevenue = Convert.ToInt32(dtGross.Rows[0]["gross"]);

            var dtTop = DBUtil.queryDataTable($@"SELECT TOP 5 d.name, SUM(bd.quantity) AS qty, SUM(CAST(bd.quantity AS BIGINT)*bd.price) AS revenue
                FROM bill_details bd JOIN bills b ON b.id = bd.bill_id JOIN drinks d ON d.id = bd.drink_id
                WHERE {dateWhere} GROUP BY d.name ORDER BY revenue DESC", ps);
            var top = dtTop.Rows.Cast<System.Data.DataRow>().Select(r =>
                (r["name"].ToString() ?? "", Convert.ToInt32(r["qty"]), Convert.ToInt32(r["revenue"]))).ToList();

            int otherQty = Math.Max(0, totalQty - top.Sum(t => t.Item2));
            int otherRev = Math.Max(0, grossItemRevenue - top.Sum(t => t.Item3));
            int discountAndPoints = grossItemRevenue - revenue;

            var dtStaff = DBUtil.queryDataTable($@"SELECT u.full_name AS name, SUM(CAST(b.total AS BIGINT)) AS revenue
                FROM bills b JOIN users u ON u.id = b.user_id
                WHERE {dateWhere} GROUP BY u.full_name ORDER BY revenue DESC", ps);
            var staff = dtStaff.Rows.Cast<System.Data.DataRow>().Select(r =>
                (r["name"].ToString() ?? "", Convert.ToInt32(r["revenue"]))).ToList();

            return (revenue, billCount, cancelled, avg, grossItemRevenue, otherQty, otherRev, discountAndPoints, daily, top, staff);
        }
    }
}
