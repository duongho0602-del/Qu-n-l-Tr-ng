using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    // Hồ sơ khai báo khi học sinh đăng ký tài khoản mới, chờ quản trị viên duyệt
    // (dùng chung hằng số trạng thái RegStatus với đăng ký giáo viên)
    [Table("tblStudentRegistration")]
    public class StudentRegistration
    {
        [Key]
        public int RegistrationID { get; set; }
        public int StudentUserID { get; set; }
        public string FullName { get; set; } = "";
        public string? StudentCode { get; set; }
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public int? ClassID { get; set; }            // lớp học sinh tự chọn khi đăng ký
        public string? Note { get; set; }
        public int? LinkedStudentID { get; set; }    // hồ sơ học sinh có sẵn được liên kết theo mã học sinh
        public string Status { get; set; } = RegStatus.Pending;
        public DateTime SubmittedDate { get; set; } = DateTime.Now;
        public DateTime? ReviewedDate { get; set; }
        public string? ReviewedBy { get; set; }
        public string? RejectReason { get; set; }
    }
}
