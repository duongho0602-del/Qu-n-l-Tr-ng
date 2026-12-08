using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    public static class RegStatus
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
    }

    // Hồ sơ khai báo khi giáo viên đăng ký tài khoản mới, chờ quản trị viên duyệt
    [Table("tblTeacherRegistration")]
    public class TeacherRegistration
    {
        [Key]
        public int RegistrationID { get; set; }
        public int TeacherUserID { get; set; }
        public string FullName { get; set; } = "";
        public string? TeacherCode { get; set; }
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? Specialization { get; set; }
        public string? Note { get; set; }
        public int? LinkedTeacherID { get; set; }
        public string Status { get; set; } = RegStatus.Pending;
        public DateTime SubmittedDate { get; set; } = DateTime.Now;
        public DateTime? ReviewedDate { get; set; }
        public string? ReviewedBy { get; set; }
        public string? RejectReason { get; set; }
    }
}
