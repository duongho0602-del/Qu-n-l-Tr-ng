using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblTeacher")]
    public class tblTeacher
    {
        [Key]
        public int TeacherID { get; set; }

        public int? TeacherUserID { get; set; }

        [Required(ErrorMessage = "Nhập mã giáo viên")]
        [StringLength(20)]
        public string? TeacherCode { get; set; }

        [Required(ErrorMessage = "Nhập họ tên")]
        [StringLength(100)]
        public string? FullName { get; set; }

        public string? Gender { get; set; }

        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        public string? Phone { get; set; }

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        public string? Address { get; set; }

        public string? Specialization { get; set; }

        public bool IsActive { get; set; } = true;
    }
}