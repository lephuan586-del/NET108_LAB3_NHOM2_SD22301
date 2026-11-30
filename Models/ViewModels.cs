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
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
        public string CurrentPassword { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu")]
        [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu nhập lại không khớp")]
        public string ConfirmPassword { get; set; } = "";
    }

    public class ProfileViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";
    }

    // --- Giỏ hàng gửi lên server dạng JSON ---
    public class BillItemInput
    {
        public int DrinkId { get; set; }
        public int Quantity { get; set; }
        public string? Note { get; set; }
    }

    public class CreateBillRequest
    {
        public List<BillItemInput> Items { get; set; } = new();
        public int? CardId { get; set; }
        public bool PayNow { get; set; } // true = thanh toán luôn (PAID), false = lưu PENDING
    }

    // --- Quản lý nhân viên ---
    public class UserCreateViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu ban đầu")]
        [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        public string Password { get; set; } = "";

        public bool Role { get; set; } // false = Nhân viên, true = Quản lý
        public bool Active { get; set; } = true;
    }

    public class UserEditViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        public bool Role { get; set; }
        public bool Active { get; set; }
    }

    // --- Đồ uống form ---
    public class DrinkFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn loại đồ uống")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên đồ uống")]
        public string Name { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Giá phải lớn hơn 0")]
        public int Price { get; set; }

        public string? Description { get; set; }
        public bool Active { get; set; } = true;
        public Microsoft.AspNetCore.Http.IFormFile? Image { get; set; }
        public string? CurrentImage { get; set; }
    }

    // --- Điều chỉnh hóa đơn (admin) ---
    public class AdjustBillViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập lý do điều chỉnh")]
        public string Reason { get; set; } = "";
        public string? PaymentMethod { get; set; }
    }
}
