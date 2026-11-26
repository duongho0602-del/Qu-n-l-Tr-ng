using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblNotification")]
    public class NotificationModel
    {
        [Key]
        public int NotificationId { get; set; }

        public int SenderID { get; set; }

        [Required]
        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
        public string? Title { get; set; }

        [Required]
        [StringLength(2000, ErrorMessage = "Nội dung tối đa 2000 ký tự")]
        public string? Content { get; set; }

        public string? TargetType { get; set; } = "Student";
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}