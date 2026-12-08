using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    // Hồ sơ giáo viên (khớp đầy đủ cột trong bảng tblTeacher)
    [Table("tblTeacher")]
    public class tblTeacher
    {
        [Key]
        public int TeacherID { get; set; }
        public int? TeacherUserID { get; set; }
        public string? TeacherCode { get; set; }
        public string? FullName { get; set; }
        public string? Gender { get; set; }              // chỉ nhận: Nam | Nữ | Khác (có CHECK trong DB)
        public DateTime? DateOfBirth { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? Specialization { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
