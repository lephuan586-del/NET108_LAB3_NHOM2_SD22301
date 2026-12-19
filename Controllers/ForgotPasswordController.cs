using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;
using System.Net;
using System.Net.Mail;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    public class ForgotPasswordController : Controller
    {
        private const int MaxOtpRequests = 5;   // số lần yêu cầu OTP / email / 10 phút
        private const int MaxOtpAttempts = 5;   // số lần nhập sai mã OTP
        private static readonly TimeSpan OtpRequestWindow = TimeSpan.FromMinutes(10);

        private readonly UserDAL _userDal;
        private readonly IConfiguration _config;
        private readonly IMemoryCache _cache;
        private readonly IWebHostEnvironment _env;

        public ForgotPasswordController(UserDAL userDal, IConfiguration config, IMemoryCache cache, IWebHostEnvironment env)
        {
            _userDal = userDal;
            _config = config;
            _cache = cache;
            _env = env;
        }

        // Bước 1: nhập email
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Index() => View(new ForgotEmailViewModel());

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult Index(ForgotEmailViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var user = _userDal.FindByEmail(model.Email.Trim());
            if (user == null || !user.Active)
            {
                ModelState.AddModelError("", user == null ? "Email không tồn tại trong hệ thống" : "Tài khoản đã bị khóa");
                return View(model);
            }

            // Giới hạn số lần yêu cầu OTP theo email + IP
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            string reqKey = $"otpreq:{ip}:{user.Email!.ToLowerInvariant()}";
            _cache.TryGetValue(reqKey, out int reqCount);
            if (reqCount >= MaxOtpRequests)
            {
                ModelState.AddModelError("", "Bạn đã yêu cầu mã quá nhiều lần, vui lòng thử lại sau");
                return View(model);
            }
            _cache.Set(reqKey, reqCount + 1, OtpRequestWindow);

            string code = Random.Shared.Next(100000, 999999).ToString();
            UserDAL.SetResetCode(user.Id, code);
            // Reset bộ đếm nhập sai khi cấp mã mới
            _cache.Remove($"otpattempt:{user.Email!.ToLowerInvariant()}");

            // Gửi email nếu có cấu hình SMTP, ngược lại chỉ hiển thị mã ở môi trường Development
            var smtp = _config.GetSection("Smtp");
            string? demoCode = null;
            if (!string.IsNullOrEmpty(smtp["Host"]))
            {
                try
                {
                    string host = smtp["Host"]!;
                    int port = int.TryParse(smtp["Port"], out int p) ? p : 25;
                    string from = smtp["From"] ?? smtp["User"] ?? "";
                    using (var client = new SmtpClient(host, port))
                    {
                        client.Credentials = new NetworkCredential(smtp["User"], smtp["Pass"]);
                        client.EnableSsl = smtp["EnableSsl"] == "true";
                        using (var mail = new MailMessage(from, user.Email ?? "", "DoMixi - Ma dat lai mat khau", $"Ma xac nhan cua ban la: {code} (hieu luc 10 phut)."))
                        {
                            client.Send(mail);
                        }
                    }
                    TempData["Msg"] = "Đã gửi mã xác nhận đến email của bạn";
                }
                catch
                {
                    TempData["Error"] = _env.IsDevelopment()
                        ? "Không gửi được email, mã demo: " + code
                        : "Không gửi được email, vui lòng thử lại sau";
                    if (_env.IsDevelopment()) demoCode = code;
                }
            }
            else if (_env.IsDevelopment())
            {
                demoCode = code;
                TempData["Msg"] = "Chế độ demo: mã xác nhận là " + code;
            }
            else
            {
                TempData["Error"] = "Hệ thống chưa cấu hình gửi email, vui lòng liên hệ quản lý";
            }

            if (_env.IsDevelopment() && demoCode != null)
                return RedirectToAction("Reset", new { email = user.Email, demo = demoCode });
            return RedirectToAction("Reset", new { email = user.Email });
        }

        // Bước 2: nhập mã + mật khẩu mới
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Reset(string email, string? demo = null)
        {
            return View(new ResetPasswordViewModel { Email = email });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult Reset(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var user = _userDal.FindByEmail(model.Email.Trim());
            if (user == null || !user.Active)
            {
                ModelState.AddModelError("", user == null ? "Email không tồn tại" : "Tài khoản đã bị khóa");
                return View(model);
            }
            // Giới hạn số lần nhập sai mã OTP theo email
            string attemptKey = $"otpattempt:{model.Email.Trim().ToLowerInvariant()}";
            _cache.TryGetValue(attemptKey, out int attempts);
            if (attempts >= MaxOtpAttempts)
            {
                ModelState.AddModelError("", "Bạn đã nhập sai mã quá nhiều lần, vui lòng yêu cầu mã mới");
                return View(model);
            }
            if (user.ResetCode != model.Code || user.ResetExpiredAt == null || user.ResetExpiredAt < DateTime.Now)
            {
                _cache.Set(attemptKey, attempts + 1, OtpRequestWindow);
                ModelState.AddModelError("", "Mã xác nhận sai hoặc đã hết hạn");
                return View(model);
            }
            _cache.Remove(attemptKey);

            UserDAL.ResetPassword(user.Id, AuthUtil.HashPassword(model.NewPassword));
            TempData["Msg"] = "Đặt lại mật khẩu thành công, vui lòng đăng nhập";
            return RedirectToAction("Login", "Login");
        }
    }
}
