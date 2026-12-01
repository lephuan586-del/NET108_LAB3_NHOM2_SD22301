using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;
using System.Diagnostics;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    public class HomeController : Controller
    {
        [AllowAnonymous]
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true && AuthUtil.IsEmployee(User))
                return RedirectToAction("StaffDashboard");
            return View();
        }

        // Tổng quan nhân viên: KPI + sparkline + phiếu gần nhất + ca hôm nay
        [Authorize(Policy = "EmployeeOnly")]
        public IActionResult StaffDashboard()
        {
            int uid = AuthUtil.UserId(User);
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);

            var daily = BillDAL.DailyStats7(uid);
            var vm = new StaffDashboardViewModel
            {
                UserName = User.Identity?.Name ?? "Nhân viên",
                Today = today,
                BillsToday = BillDAL.CountByUserDate(uid, today),
                BillsYesterday = BillDAL.CountByUserDate(uid, yesterday),
                RevenueToday = BillDAL.RevenueByUserDate(uid, today),
                RevenueYesterday = BillDAL.RevenueByUserDate(uid, yesterday),
                PendingCount = BillDAL.CountPendingByUser(uid),
                PendingYesterday = BillDAL.CountByUserDate(uid, yesterday, "PENDING"),
                MembersToday = MemberDAL.CountJoinedOn(today),
                MembersYesterday = MemberDAL.CountJoinedOn(yesterday),
                PaidCountToday = BillDAL.CountByUserDate(uid, today, "PAID"),
                RecentBills = BillDAL.Search(null, null, uid, null, null, null, null).Take(5).ToList(),
                TodayShifts = WorkScheduleDAL.Search(today, uid)
            };
            vm.AvgPerBill = vm.PaidCountToday > 0 ? vm.RevenueToday / vm.PaidCountToday : 0;
            vm.ShowAvgCard = vm.MembersToday == 0 && vm.MembersYesterday == 0;

            // Sparkline 7 ngày (đủ cả ngày không có dữ liệu)
            for (int i = 6; i >= 0; i--)
            {
                var day = today.AddDays(-i);
                var hit = daily.FirstOrDefault(x => x.Day == day);
                vm.SparkLabels.Add(day.ToString("dd/MM"));
                vm.SparkCounts.Add(hit.Count);
                vm.SparkRevenue.Add(hit.Revenue);
            }
            return View(vm);
        }

        [Authorize]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
