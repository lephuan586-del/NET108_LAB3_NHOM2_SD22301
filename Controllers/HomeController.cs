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
            if (User.Identity?.IsAuthenticated == true)
            {
                if (AuthUtil.IsEmployee(User)) return RedirectToAction("Create", "Bills");
                if (AuthUtil.IsManager(User)) return RedirectToAction("AdminDashboard");
            }
            return View();
        }

        // Tổng quan quản lý: KPI + biểu đồ doanh thu + top món + nhân viên trực
        [Authorize(Policy = "ManagerOnly")]
        public IActionResult AdminDashboard(int days = 30)
        {
            if (days != 7 && days != 30 && days != 90) days = 30;
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);

            var revN = BillDAL.DailyRevenue(days);
            var status = BillDAL.StatusCounts();
            var vm = new AdminDashboardViewModel
            {
                Today = today,
                Days = days,
                RevenueToday = BillDAL.RevenueByDate(today),
                RevenueYesterday = BillDAL.RevenueByDate(yesterday),
                BillsToday = BillDAL.CountBills(today),
                BillsYesterday = BillDAL.CountBills(yesterday),
                PendingCount = BillDAL.CountBills(null, "PENDING"),
                PendingYesterday = BillDAL.CountBills(yesterday, "PENDING"),
                Members7d = MemberDAL.CountJoinedRange(today.AddDays(-6), today.AddDays(1)),
                MembersPrev7d = MemberDAL.CountJoinedRange(today.AddDays(-13), today.AddDays(-6)),
                ActiveDrinks = DrinkDAL.GetActiveForSale().Count,
                StatusPaid = status.GetValueOrDefault("PAID"),
                StatusPending = status.GetValueOrDefault("PENDING"),
                StatusCancelled = status.GetValueOrDefault("CANCELLED"),
                RecentBills = BillDAL.Search(null, null, null, null, null, null, null).Take(8).ToList(),
                TopDrinks = BillDAL.TopDrinks(days),
                RevByStaff = BillDAL.RevenueByStaff(days),
                PayMethods = BillDAL.PaymentMethodCounts(),
                StaffToday = WorkScheduleDAL.Search(today, null).Select(s => s.UserName ?? "").Where(n => n != "").Distinct().ToList()
            };

            // Sparkline 7 ngày
            var daily7 = BillDAL.DailyRevenue(7);
            var dailyCounts7 = BillDAL.DailyCounts(7);
            var dailyMembers7 = MemberDAL.DailyJoined(7);
            for (int i = 6; i >= 0; i--)
            {
                var day = today.AddDays(-i);
                vm.SparkLabels.Add(day.ToString("dd/MM"));
                vm.SparkRevenue.Add(daily7.FirstOrDefault(x => x.Day == day).Revenue);
                var dc = dailyCounts7.FirstOrDefault(x => x.Day == day);
                vm.SparkBillCounts.Add(dc.TotalCount);
                vm.SparkPendingCounts.Add(dc.PendingCount);
                vm.SparkMembers7d.Add(dailyMembers7.FirstOrDefault(x => x.Day == day).Count);
            }

            // Nhan + du lieu du N ngay cho bieu do vung
            var map = revN.ToDictionary(x => x.Day, x => x.Revenue);
            for (int i = days - 1; i >= 0; i--)
            {
                var day = today.AddDays(-i);
                vm.Rev30Labels.Add(day.ToString("dd/MM"));
                vm.Rev30Data.Add(map.GetValueOrDefault(day));
            }
            return View(vm);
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

        public IActionResult Privacy()
        {
            return View();
        }

        [Authorize]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int? code = null)
        {
            int status = code is >= 400 and < 600 ? code.Value : 500;
            Response.StatusCode = status;
            ViewBag.Code = status;
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
