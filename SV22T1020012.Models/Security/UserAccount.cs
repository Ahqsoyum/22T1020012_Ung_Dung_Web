using System.ComponentModel.DataAnnotations;

namespace SV22T1020012.Models.Security
{
    public class UserAccount
    {
        public string UserId { get; set; } = "";
        public string UserName { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Photo { get; set; } = "";
        public string RoleNames { get; set; } = "";
    }

    public class LoginInput
    {
        [Required(ErrorMessage = "Vui lòng nhập Email")]
        public string Username { get; set; } = "";
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        public string Password { get; set; } = "";
    }

    public class RegisterInput
    {
        [Required(ErrorMessage = "Tên không được để trống")]
        public string DisplayName { get; set; } = "";

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        [RegularExpression(@"^\d{10,11}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string Phone { get; set; } = ""; // Thêm mới

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Username { get; set; } = ""; // Dùng Email làm UserName

        [Required(ErrorMessage = "Mật khẩu không được để trống")]
        [MinLength(6, ErrorMessage = "Mật khẩu ít nhất 6 ký tự")]
        public string Password { get; set; } = "";

        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string ConfirmPassword { get; set; } = "";
    }

    public class ChangePasswordInput
    {
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
        public string OldPassword { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [MinLength(6, ErrorMessage = "Mật khẩu mới phải từ 6 ký tự")]
        public string NewPassword { get; set; } = "";

        [Compare("NewPassword", ErrorMessage = "Xác nhận mật khẩu không khớp")]
        public string ConfirmPassword { get; set; } = "";
    }

    public class ChangeInformationInput
    {
        public string CurrentEmail { get; set; } = ""; // Bắt buộc để định danh

        public string? NewEmail { get; set; } // Cho phép null

        public string? CustomerName { get; set; } // Cho phép null

        public string? ContactName { get; set; } // Cho phép null

        public string? Phone { get; set; } // Cho phép null
    }
}