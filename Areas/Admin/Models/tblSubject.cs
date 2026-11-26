using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblSubject")]
    public class tblSubject
    {
        [Key]
        public int SubjectID { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã môn")]
        [StringLength(20, ErrorMessage = "Mã môn tối đa 20 ký tự")]
        public string? SubjectCode { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên môn")]
        [StringLength(100, ErrorMessage = "Tên môn tối đa 100 ký tự")]
        public string? SubjectName { get; set; }

        [Range(0, 1000, ErrorMessage = "Số tiết không hợp lệ")]
        public int? TotalPeriods { get; set; }

        [StringLength(255, ErrorMessage = "Mô tả tối đa 255 ký tự")]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;
    }
}