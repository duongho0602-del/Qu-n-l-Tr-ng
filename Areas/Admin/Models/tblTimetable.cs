using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Areas.Admin.Models
{
    [Table("tblTimetable")]
    public class tblTimetable
    {
        [Key]
        public int ID { get; set; }

        [Display(Name = "Lớp")]
        [Required(ErrorMessage = "Vui lòng chọn lớp")]
        public int ClassID { get; set; }

        [Display(Name = "Giáo viên")]
        [Required(ErrorMessage = "Vui lòng chọn giáo viên")]
        public int TeacherUserID { get; set; }

        [Display(Name = "Thứ")]
        [Range(2, 7, ErrorMessage = "Thứ phải từ 2 đến 7")]
        public int DayOfWeek { get; set; }

        [Display(Name = "Tiết")]
        [Range(1, 10, ErrorMessage = "Tiết phải từ 1 đến 10")]
        public int Period { get; set; }

        [Display(Name = "Môn học")]
        [Required(ErrorMessage = "Vui lòng nhập môn học")]
        [StringLength(100)]
        public string SubjectName { get; set; } = string.Empty;

        [Display(Name = "Phòng")]
        [StringLength(50)]
        public string? Room { get; set; }

        [Display(Name = "Nội dung bài")]
        [StringLength(200)]
        public string? Note { get; set; }

        [Display(Name = "Trạng thái")]
        public bool? IsActive { get; set; }

        [Display(Name = "Học kỳ")]
        public int? SemesterID { get; set; }

        [NotMapped]
        public string? ClassName { get; set; }
    }
}