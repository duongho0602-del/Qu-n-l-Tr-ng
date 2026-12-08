using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace aznews.Models
{
    public class AccountRow
    {
        public int Id { get; set; }
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public bool IsActive { get; set; } = true;
        public bool HasProfile { get; set; }
        public string ProfileName { get; set; } = "";
        public string ProfileCode { get; set; } = "";
        public string ClassName { get; set; } = "";
        public int TimetableCount { get; set; }
        public string RegStatus { get; set; } = "";   // Pending | Approved | Rejected (giáo viên đăng ký mới)
        public int RegId { get; set; }
    }

    public class AccountIndexViewModel
    {
        public const int PageSize = 15;

        public string Role { get; set; } = "student";      // "teacher" | "student"
        public string? Q { get; set; }
        public string Status { get; set; } = "all";         // all | active | locked | noprofile
        public int Page { get; set; } = 1;
        public int TotalRows { get; set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalRows / (double)PageSize));

        public int TeacherTotal { get; set; }
        public int TeacherLocked { get; set; }
        public int TeacherNoProfile { get; set; }
        public int TeacherPending { get; set; }
        public int StudentTotal { get; set; }
        public int StudentLocked { get; set; }
        public int StudentNoProfile { get; set; }
        public int StudentPending { get; set; }
        public int AdminTotal { get; set; }
        public int TeacherActive => TeacherTotal - TeacherLocked;
        public int StudentActive => StudentTotal - StudentLocked;

        public List<AccountRow> Rows { get; set; } = new();
    }

    public class AccountEditViewModel
    {
        public string Role { get; set; } = "student";
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [StringLength(100, ErrorMessage = "Tên đăng nhập tối đa 100 ký tự")]
        public string? UserName { get; set; }

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(200, ErrorMessage = "Email tối đa 200 ký tự")]
        public string? Email { get; set; }

        public bool IsActive { get; set; } = true;
        public int? ClassID { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự")]
        public string? NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string? ConfirmPassword { get; set; }

        public string ProfileInfo { get; set; } = "";
        public bool LockedByApproval { get; set; }    // tài khoản chưa được duyệt hồ sơ
        public List<SelectListItem> Classes { get; set; } = new();
    }

    public class AccountDeleteViewModel
    {
        public string Role { get; set; } = "student";
        public int Id { get; set; }
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public string ProfileInfo { get; set; } = "";
        public bool CanDelete { get; set; } = true;
        public string BlockReason { get; set; } = "";
        public List<string> Notes { get; set; } = new();
    }
}
