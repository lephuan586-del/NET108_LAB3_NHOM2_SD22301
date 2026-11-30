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
            ViewBag.From = from; ViewBag.To = to;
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
            sb.AppendLine("Top đồ uống bán chạy,Số lượng,Doanh thu");
            foreach (var t in data.Value.TopDrinks)
                sb.AppendLine($"{t.Name},{t.Qty},{t.Revenue}");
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

        private (int Revenue, int BillCount, List<(string Name, int Qty, int Revenue)> TopDrinks, List<(string Name, int Revenue)> ByStaff)? GetReportData(DateTime? from, DateTime? to)
        {
            List<object> ps = new List<object>
            {
                (object?)from ?? DBNull.Value,
                (object?)to ?? DBNull.Value
            };
            string dateWhere = "(@1 IS NULL OR b.created_at >= @1) AND (@2 IS NULL OR b.created_at < DATEADD(day,1,@2)) AND b.status = 'PAID'";

            var dtSum = DBUtil.queryDataTable($"SELECT ISNULL(SUM(total),0) AS revenue, COUNT(*) AS cnt FROM bills b WHERE {dateWhere}", ps);
            int revenue = Convert.ToInt32(dtSum.Rows[0]["revenue"]);
            int billCount = Convert.ToInt32(dtSum.Rows[0]["cnt"]);
            if (billCount == 0) return null;

            var dtTop = DBUtil.queryDataTable($@"SELECT TOP 5 d.name, SUM(bd.quantity) AS qty, SUM(bd.quantity*bd.price) AS revenue
                FROM bill_details bd JOIN bills b ON b.id = bd.bill_id JOIN drinks d ON d.id = bd.drink_id
                WHERE {dateWhere} GROUP BY d.name ORDER BY revenue DESC", ps);
            var top = dtTop.Rows.Cast<System.Data.DataRow>().Select(r =>
                (r["name"].ToString() ?? "", Convert.ToInt32(r["qty"]), Convert.ToInt32(r["revenue"]))).ToList();

            var dtStaff = DBUtil.queryDataTable($@"SELECT u.full_name AS name, SUM(b.total) AS revenue
                FROM bills b JOIN users u ON u.id = b.user_id
                WHERE {dateWhere} GROUP BY u.full_name ORDER BY revenue DESC", ps);
            var staff = dtStaff.Rows.Cast<System.Data.DataRow>().Select(r =>
                (r["name"].ToString() ?? "", Convert.ToInt32(r["revenue"]))).ToList();

            return (revenue, billCount, top, staff);
        }
    }
}
