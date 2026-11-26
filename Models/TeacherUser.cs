using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("TeacherUser")]
    public class TeacherUser
    {
        [Key]
        public int TeacherUserID { get; set; }
        public string? TeacherUserName { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public bool? IsActive { get; set; }
    }
}