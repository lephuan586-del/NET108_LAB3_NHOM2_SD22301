using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;
using System.Net;
using System.Net.Mail;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    public class ForgotPasswordController : Controller
    {
        private readonly UserDAL _userDal;
        private readonly IConfiguration _config;

        public ForgotPasswordController(UserDAL userDal, IConfiguration config)
        {
            _userDal = userDal;
            _config = config;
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
            if (user == null)
            {
                ModelState.AddModelError("", "Email không tồn tại trong hệ thống");
                return View(model);
            }

            string code = Random.Shared.Next(100000, 999999).ToString();
            UserDAL.SetResetCode(user.Id, code);

            // Gửi email nếu có cấu hình SMTP, ngược lại hiển thị mã (demo)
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
                    TempData["Msg"] = "Không gửi được email, mã demo: " + code;
                }
            }
            else
            {
                demoCode = code;
                TempData["Msg"] = "Chế độ demo: mã xác nhận là " + code;
            }

            return RedirectToAction("Reset", new { email = user.Email, demo = demoCode });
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
            if (user == null)
            {
                ModelState.AddModelError("", "Email không tồn tại");
                return View(model);
            }
            if (user.ResetCode != model.Code || user.ResetExpiredAt == null || user.ResetExpiredAt < DateTime.Now)
            {
                ModelState.AddModelError("", "Mã xác nhận sai hoặc đã hết hạn");
                return View(model);
            }

            UserDAL.ResetPassword(user.Id, AuthUtil.HashPassword(model.NewPassword));
            TempData["Msg"] = "Đặt lại mật khẩu thành công, vui lòng đăng nhập";
            return RedirectToAction("Login", "Login");
        }
    }
}
