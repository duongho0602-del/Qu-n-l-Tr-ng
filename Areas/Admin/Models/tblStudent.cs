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
        public string? StudentCode { get; set; }
        public string? FullName { get; set; }
        public int? ClassID { get; set; }
        public bool IsActive { get; set; } = true;

        [ForeignKey("ClassID")]
        public tblSchoolGradeClass? SchoolGradeClass { get; set; }
    }
}