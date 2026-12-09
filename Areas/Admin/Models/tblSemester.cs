using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblSemester")]
    public class tblSemester
    {
        [Key]
        public int SemesterID { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập năm học")]
        public string? SchoolYear { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên học kỳ")]
        public string? SemesterName { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime EndDate { get; set; }

        public bool IsCurrent { get; set; }
    }
}