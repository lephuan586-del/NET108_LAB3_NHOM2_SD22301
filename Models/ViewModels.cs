using System.ComponentModel.DataAnnotations;

namespace NET108_LAB3_NHOM2_SD22301.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }

    public class ForgotEmailViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";
    }

    public class ResetPasswordViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mã xác nhận")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Mã gồm 6 chữ số")]
        public string Code { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu")]
        [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu nhập lại không khớp")]
        public string ConfirmPassword { get; set; } = "";
    }

    public class ChangePasswordViewModel
    {
        [Display(Name = "Mật khẩu hiện tại")]
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
        public string CurrentPassword { get; set; } = "";

        [Display(Name = "Mật khẩu mới")]
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        public string NewPassword { get; set; } = "";

        [Display(Name = "Xác nhận mật khẩu")]
        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu")]
        [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu nhập lại không khớp")]
        public string ConfirmPassword { get; set; } = "";
    }

    public class ProfileViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Họ và tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
        public string FullName { get; set; } = "";

        [Display(Name = "Số điện thoại")]
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [StringLength(10, ErrorMessage = "Số điện thoại gồm 10 chữ số")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số")]
        public string Phone { get; set; } = "";

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [StringLength(100, ErrorMessage = "Email tối đa 100 ký tự")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";
    }

    // --- Giới hạn an toàn POS ---
    public static class PosLimits
    {
        public const int MinQtyPerLine = 1;
        public const int MaxQtyPerLine = 99;
        public const int MaxLinesPerBill = 50;
        public const int MaxTotalQtyPerBill = 500;
        public const int MaxBillTotal = 100_000_000;
    }

    // --- Giỏ hàng gửi lên server dạng JSON ---
    public class BillItemInput
    {
        public int DrinkId { get; set; }
        public int Quantity { get; set; }
        public string? Note { get; set; }
        public int? SugarLevel { get; set; }
        public string? IceLevel { get; set; }
    }

    public class CreateBillRequest
    {
        public List<BillItemInput> Items { get; set; } = new();
        public int? CardId { get; set; }
        public bool PayNow { get; set; } // true = thanh toán luôn (PAID), false = lưu PENDING
        public int? MemberId { get; set; } // hội viên gắn vào phiếu
        [Range(0, int.MaxValue, ErrorMessage = "Số điểm sử dụng không hợp lệ")]
        public int PointsUsed { get; set; } // số điểm dùng (0 = không dùng)
        public string? PaymentMethod { get; set; } // CASH / TRANSFER / CARD (khi PayNow)
        public int? CashReceived { get; set; } // tiền khách đưa (tiền mặt)
        public bool ConfirmReceived { get; set; } // xác nhận đã nhận tiền (TRANSFER/CARD)
        public string? RequestId { get; set; } // chống gửi trùng từ client
    }

    // --- Quản lý nhân viên ---
    public class UserCreateViewModel
    {
        [Display(Name = "Họ và tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
        public string FullName { get; set; } = "";

        [Display(Name = "Số điện thoại")]
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [StringLength(10, ErrorMessage = "Số điện thoại gồm 10 chữ số")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số")]
        public string Phone { get; set; } = "";

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [StringLength(100, ErrorMessage = "Email tối đa 100 ký tự")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        [Display(Name = "Mật khẩu ban đầu")]
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu ban đầu")]
        [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        [StringLength(100, ErrorMessage = "Mật khẩu tối đa 100 ký tự")]
        public string Password { get; set; } = "";

        public bool Role { get; set; } // false = Nhân viên, true = Quản lý
        public bool Active { get; set; } = true;
    }

    public class UserEditViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Họ và tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
        public string FullName { get; set; } = "";

        [Display(Name = "Số điện thoại")]
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [StringLength(10, ErrorMessage = "Số điện thoại gồm 10 chữ số")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số")]
        public string Phone { get; set; } = "";

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [StringLength(100, ErrorMessage = "Email tối đa 100 ký tự")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        public bool Role { get; set; }
        public bool Active { get; set; }
    }

    // --- Đồ uống form ---
    public class DrinkFormViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Loại đồ uống")]
        [Required(ErrorMessage = "Vui lòng chọn loại đồ uống")]
        public int CategoryId { get; set; }

        [Display(Name = "Tên đồ uống")]
        [Required(ErrorMessage = "Vui lòng nhập tên đồ uống")]
        [StringLength(250, ErrorMessage = "Tên đồ uống tối đa 250 ký tự")]
        public string Name { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Giá phải lớn hơn 0")]
        public int Price { get; set; }

        public string? Description { get; set; }
        public bool Active { get; set; } = true;
        public Microsoft.AspNetCore.Http.IFormFile? Image { get; set; }
        [Url(ErrorMessage = "Liên kết ảnh không hợp lệ")]
        [StringLength(500, ErrorMessage = "Liên kết ảnh quá dài")]
        public string? ImageUrl { get; set; }
        public string? CurrentImage { get; set; }
    }

    // --- Điều chỉnh hóa đơn (admin) ---
    public class AdjustBillViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập lý do điều chỉnh")]
        [StringLength(250, ErrorMessage = "Lý do tối đa 250 ký tự")]
        public string Reason { get; set; } = "";
        public string? PaymentMethod { get; set; }
        public int? CashReceived { get; set; }
    }

    // --- Hội viên ---
    public class MemberRegisterViewModel
    {
        [Display(Name = "Họ và tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
        public string FullName { get; set; } = "";

        [Display(Name = "Số điện thoại")]
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [StringLength(10, ErrorMessage = "Số điện thoại gồm 10 chữ số")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số")]
        public string Phone { get; set; } = "";

        [Display(Name = "Email")]
        [StringLength(100, ErrorMessage = "Email tối đa 100 ký tự")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Ngày sinh")]
        public DateTime? Birthday { get; set; }

        [MustBeTrue(ErrorMessage = "Khách phải đồng ý lưu thông tin")]
        public bool Consent { get; set; }
    }

    public class MemberEditViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Họ và tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
        public string FullName { get; set; } = "";

        [Display(Name = "Số điện thoại")]
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [StringLength(10, ErrorMessage = "Số điện thoại gồm 10 chữ số")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số")]
        public string Phone { get; set; } = "";

        [Display(Name = "Email")]
        [StringLength(100, ErrorMessage = "Email tối đa 100 ký tự")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Ngày sinh")]
        public DateTime? Birthday { get; set; }
    }

    public class PointAdjustViewModel
    {
        public int MemberId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điểm (+/-)")]
        public int Points { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lý do")]
        public string Reason { get; set; } = "";
    }

    // --- Khuyến mãi ---
    public class PromotionFormViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Mã khuyến mãi")]
        [Required(ErrorMessage = "Vui lòng nhập mã khuyến mãi")]
        [StringLength(20, ErrorMessage = "Mã khuyến mãi tối đa 20 ký tự")]
        public string Code { get; set; } = "";

        [Display(Name = "Tên khuyến mãi")]
        [Required(ErrorMessage = "Vui lòng nhập tên khuyến mãi")]
        [StringLength(100, ErrorMessage = "Tên khuyến mãi tối đa 100 ký tự")]
        public string Name { get; set; } = "";

        [Display(Name = "Loại giảm")]
        [Required(ErrorMessage = "Vui lòng chọn loại giảm")]
        public string DiscountType { get; set; } = "PERCENT"; // PERCENT / AMOUNT

        [Display(Name = "Mức giảm")]
        [Range(1, int.MaxValue, ErrorMessage = "Mức giảm phải lớn hơn 0")]
        public int DiscountValue { get; set; }

        [Display(Name = "Giá trị tối thiểu (đ)")]
        [Range(0, int.MaxValue, ErrorMessage = "Giá trị tối thiểu phải từ 0 trở lên")]
        public int MinOrder { get; set; }

        [Display(Name = "Giảm tối đa (đ, chỉ áp dụng loại %)")]
        [Range(1, int.MaxValue, ErrorMessage = "Giảm tối đa phải lớn hơn 0")]
        public int? MaxDiscount { get; set; }

        [Display(Name = "Ngày bắt đầu")]
        [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu")]
        [DataType(DataType.DateTime)]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [Display(Name = "Ngày kết thúc")]
        [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc")]
        [DataType(DataType.DateTime)]
        public DateTime EndDate { get; set; } = DateTime.Today.AddDays(30);

        [Display(Name = "Đang áp dụng")]
        public bool Active { get; set; } = true;
    }

    // --- Ca làm việc ---
    public class ShiftFormViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Tên ca")]
        [Required(ErrorMessage = "Vui lòng nhập tên ca")]
        public string Name { get; set; } = "";

        [Display(Name = "Giờ bắt đầu")]
        [Required(ErrorMessage = "Vui lòng nhập giờ bắt đầu")]
        [DataType(DataType.Time)]
        public TimeSpan StartTime { get; set; }

        [Display(Name = "Giờ kết thúc")]
        [Required(ErrorMessage = "Vui lòng nhập giờ kết thúc")]
        [DataType(DataType.Time)]
        public TimeSpan EndTime { get; set; }

        [Display(Name = "Đang dùng")]
        public bool Active { get; set; } = true;
    }

    public class ScheduleAssignViewModel
    {
        [Required(ErrorMessage = "Vui lòng chọn ngày")]
        [DataType(DataType.Date)]
        public DateTime WorkDate { get; set; } = DateTime.Today;

        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn ca")]
        public int ShiftId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn nhân viên")]
        public int UserId { get; set; }
    }
}

namespace NET108_LAB3_NHOM2_SD22301.Models
{
    /// <summary>Dữ liệu trang tổng quan nhân viên</summary>
    public class StaffDashboardViewModel
    {
        public string UserName { get; set; } = "";
        public DateTime Today { get; set; }
        public int BillsToday { get; set; }
        public int BillsYesterday { get; set; }
        public int RevenueToday { get; set; }
        public int RevenueYesterday { get; set; }
        public int PendingCount { get; set; }
        public int PendingYesterday { get; set; }
        public int MembersToday { get; set; }
        public int MembersYesterday { get; set; }
        public int PaidCountToday { get; set; }
        public int AvgPerBill { get; set; }
        public bool ShowAvgCard { get; set; } // true = KPI4 hiển thị TB/phiếu thay vì hội viên mới
        public List<string> SparkLabels { get; set; } = new();
        public List<int> SparkCounts { get; set; } = new();
        public List<int> SparkRevenue { get; set; } = new();
        public List<DAL.BillDAL> RecentBills { get; set; } = new();
        public List<DAL.WorkScheduleDAL> TodayShifts { get; set; } = new();
    }
}

namespace NET108_LAB3_NHOM2_SD22301.Models
{
    /// <summary>Dữ liệu trang dashboard quản lý</summary>
    public class AdminDashboardViewModel
    {
        public DateTime Today { get; set; }
        public int RevenueToday { get; set; }
        public int RevenueYesterday { get; set; }
        public int BillsToday { get; set; }
        public int BillsYesterday { get; set; }
        public int PendingCount { get; set; }
        public int PendingYesterday { get; set; }
        public int Members7d { get; set; }
        public int MembersPrev7d { get; set; }
        public int ActiveDrinks { get; set; }
        public List<string> Rev30Labels { get; set; } = new();
        public List<int> Rev30Data { get; set; } = new();
        public int StatusPaid { get; set; }
        public int StatusPending { get; set; }
        public int StatusCancelled { get; set; }
        public int StatusTotal => StatusPaid + StatusPending + StatusCancelled;
        public int Days { get; set; } = 30;
        public List<DAL.BillDAL> RecentBills { get; set; } = new();
        public List<(string Name, int Qty)> TopDrinks { get; set; } = new();
        public List<(string Name, int Revenue)> RevByStaff { get; set; } = new();
        public Dictionary<string, int> PayMethods { get; set; } = new();
        public List<string> StaffToday { get; set; } = new();
        public List<string> SparkLabels { get; set; } = new();
        public List<int> SparkRevenue { get; set; } = new();
        public List<int> SparkBillCounts { get; set; } = new();
        public List<int> SparkPendingCounts { get; set; } = new();
        public List<int> SparkMembers7d { get; set; } = new();
        public int SparkMax => SparkRevenue.Count == 0 ? 1 : Math.Max(1, SparkRevenue.Max());
    }
}
