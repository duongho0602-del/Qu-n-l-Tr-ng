using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblStudent")]
    public class tblStudent
    {
        [Key]
        public int StudentID { get; set; }

        public int? StudentUserID { get; set; }

        [Required(ErrorMessage = "Nhập mã học sinh")]
        [StringLength(20)]
        public string? StudentCode { get; set; }

        [Required(ErrorMessage = "Nhập họ tên")]
        [StringLength(100)]
        public string? FullName { get; set; }

        public string? Gender { get; set; }

        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        public string? Phone { get; set; }
        public string? Address { get; set; }

        public int? ClassID { get; set; }
        public bool IsActive { get; set; } = true;

        [ForeignKey("ClassID")]
        public tblSchoolGradeClass? SchoolGradeClass { get; set; }
    }
}