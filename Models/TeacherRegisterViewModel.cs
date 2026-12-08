using System.ComponentModel.DataAnnotations;

namespace aznews.Models
{
    public class TeacherRegisterViewModel
    {
        // ---- 1. Thông tin tài khoản ----
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập từ 3 đến 50 ký tự")]
        [RegularExpression(@"^[A-Za-z0-9_.@\-]+$", ErrorMessage = "Chỉ dùng chữ không dấu, số và các ký tự _ . - @")]
        public string? UserName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(200)]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        public string? Password { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu")]
        [Compare("Password", ErrorMessage = "Mật khẩu nhập lại không khớp")]
        public string? ConfirmPassword { get; set; }

        // ---- 2. Thông tin cá nhân ----
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [StringLength(150)]
        public string? FullName { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn giới tính")]
        public string? Gender { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày sinh")]
        public DateTime? DateOfBirth { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^(0|\+84)\d{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ (ví dụ 0912345678)")]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập chuyên môn / môn giảng dạy")]
        [StringLength(100)]
        public string? Specialization { get; set; }

        [StringLength(255)]
        public string? Address { get; set; }

        // ---- 3. Liên kết hồ sơ ----
        [StringLength(50)]
        public string? TeacherCode { get; set; }

        [StringLength(500)]
        public string? Note { get; set; }
    }
}
