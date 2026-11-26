using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblSchoolGradeClass")]
    public class tblSchoolGradeClass
    {
        [Key]
        public int ID { get; set; }

        public string? SchoolName { get; set; }
        public string? GradeName { get; set; }
        public string? ClassName { get; set; }
        public string? SchoolYear { get; set; }
        public bool IsActive { get; set; } = true;
    }
}