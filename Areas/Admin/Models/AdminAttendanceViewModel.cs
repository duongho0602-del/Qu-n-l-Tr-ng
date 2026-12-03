using aznews.Models;

namespace aznews.Areas.Admin.Models
{
    // Một dòng trong bảng tổng quan: tình hình điểm danh của 1 lớp trong 1 ngày
    public class AdminAttendanceClassRow
    {
        public int ClassId { get; set; }
        public string ClassName { get; set; } = string.Empty;
        public int Total { get; set; }        // Sĩ số
        public int Present { get; set; }      // Có mặt
        public int Late { get; set; }         // Đi trễ
        public int Excused { get; set; }      // Vắng có phép
        public int Absent { get; set; }       // Vắng không phép
        public int Recorded { get; set; }     // Số học sinh đã có bản ghi điểm danh
        public string? TakenBy { get; set; }  // Người điểm danh

        public bool Taken => Recorded > 0;
        public int Attended => Present + Late;
        public double? Rate => Taken && Total > 0 ? Attended * 100.0 / Total : null;
    }

    public class AdminAttendanceViewModel
    {
        public DateTime Date { get; set; } = DateTime.Today;
        public List<AdminAttendanceClassRow> Classes { get; set; } = new();

        // Tổng hợp toàn trường trong ngày (chỉ tính các lớp đã điểm danh)
        public int TotalStudents { get; set; }
        public int TakenStudents { get; set; }
        public int Present { get; set; }
        public int Late { get; set; }
        public int Excused { get; set; }
        public int Absent { get; set; }
        public int ClassesTaken { get; set; }
        public double? Rate => TakenStudents > 0 ? (Present + Late) * 100.0 / TakenStudents : null;

        // Chi tiết 1 lớp đang xem / sửa
        public int? ClassId { get; set; }
        public string ClassName { get; set; } = string.Empty;
        public bool AlreadySaved { get; set; }
        public List<AttendanceStudentRow> Students { get; set; } = new();
    }
}
