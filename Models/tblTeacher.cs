using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    // Chỉ map các cột cần dùng (liên kết tài khoản TeacherUser với hồ sơ giáo viên)
    [Table("tblTeacher")]
    public class tblTeacher
    {
        [Key]
        public int TeacherID { get; set; }
        public int? TeacherUserID { get; set; }
        public string? TeacherCode { get; set; }
        public string? FullName { get; set; }
    }
}
