using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    
    [Table("tblAttendance")]
    public class TblAttendance
    {
        [Key]
        public long AttendanceId { get; set; }

        public int ClassId { get; set; }

        public int StudentId { get; set; }

        
        [Column("AttendDate", TypeName = "date")]
        public DateTime AttendanceDate { get; set; }

        public int Status { get; set; }

        [StringLength(200)]
        public string? Note { get; set; }

        public int? TeacherId { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    
    public static class AttendanceStatus
    {
        public const int Present = 1;          // Có mặt
        public const int ExcusedAbsent = 2;    // Vắng có phép
        public const int UnexcusedAbsent = 3;  // Vắng không phép
        public const int Late = 4;             // Đi trễ

        
        public static readonly (int Value, string Label, string Css, string Short)[] All =
        {
            (Present, "Có mặt", "present", "Có mặt"),
            (Late, "Đi trễ", "late", "Đi trễ"),
            (ExcusedAbsent, "Vắng có phép", "excused", "Có phép"),
            (UnexcusedAbsent, "Vắng không phép", "absent", "Không phép"),
        };

        public static bool IsValid(int value) => value >= Present && value <= Late;
    }

   

    public class AttendanceOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }   // Mã học sinh
        public int Count { get; set; }      // Sĩ số của lớp
    }

    public class AttendanceStudentRow
    {
        public int StudentId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public int Status { get; set; } = AttendanceStatus.Present;
        public string? Note { get; set; }
    }

    public class AttendanceIndexViewModel
    {
        public List<AttendanceOption> Classes { get; set; } = new();
        public int? ClassId { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        public bool AlreadySaved { get; set; }
        public List<AttendanceStudentRow> Students { get; set; } = new();
    }

  
    public class AttendanceItem
    {
        public int StudentId { get; set; }
        public int Status { get; set; }
        public string? Note { get; set; }
    }
}