using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Areas.Student.Models
{
    [Table("StudentUser")]
    public class StudentUser
    {
        [Key]
        public int StudentUserID { get; set; }
        public string? StudentUserName { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public bool? IsActive { get; set; }
        public int? ClassID { get; set; }
    }
}