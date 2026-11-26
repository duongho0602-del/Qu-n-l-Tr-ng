using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblSemester")]
    public class tblSemester
    {
        [Key]
        public int SemesterID { get; set; }
        public string? SchoolYear { get; set; }
        public string? SemesterName { get; set; }
        public bool IsCurrent { get; set; }
    }
}