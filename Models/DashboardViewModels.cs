using aznews.Areas.Admin.Models;
using Microsoft.EntityFrameworkCore;

namespace aznews.Models
{
    // ===== Dòng dữ liệu dùng chung cho trang Tổng quan =====
    public class ScoreRaw
    {
        public long ScoreID { get; set; }
        public int StudentID { get; set; }
        public int SubjectID { get; set; }
        public decimal Value { get; set; }
        public int Coef { get; set; }
    }

    public class SubjectScore
    {
        public int StudentID { get; set; }
        public int SubjectID { get; set; }
        public decimal Avg { get; set; }
    }

    public class GradeBucket
    {
        public string Label { get; set; } = "";
        public int Count { get; set; }
        public int Percent { get; set; }
        public string Css { get; set; } = "bg-success";
    }

    public class SubjectStatRow
    {
        public string Name { get; set; } = "";
        public decimal? Avg { get; set; }
        public decimal? ClassAvg { get; set; }
        public int StudentCount { get; set; }
        public string Rank => ScoreHelper.Classify(Avg);
    }

    public class RecentScoreRow
    {
        public string StudentName { get; set; } = "";
        public string StudentCode { get; set; } = "";
        public string ClassName { get; set; } = "";
        public string SubjectName { get; set; } = "";
        public string TypeName { get; set; } = "";
        public decimal Value { get; set; }
        public string DateText { get; set; } = "";
    }

    public class ClassStatRow
    {
        public int ClassId { get; set; }
        public string ClassName { get; set; } = "";
        public string SchoolYear { get; set; } = "";
        public int StudentCount { get; set; }
        public int ScoreCount { get; set; }
        public decimal? Avg { get; set; }
    }

    public class AlertRow
    {
        public string Text { get; set; } = "";
        public int Count { get; set; }
        public string Link { get; set; } = "#";
    }

    public class LessonRow
    {
        public int Period { get; set; }
        public string SubjectName { get; set; } = "";
        public string ClassName { get; set; } = "";
        public string TeacherName { get; set; } = "";
        public string Room { get; set; } = "";
        public string Note { get; set; } = "";
        public string Session => Period <= 5 ? "Sáng" : "Chiều";
    }

    public class NoticeRow
    {
        public string Title { get; set; } = "";
        public string Content { get; set; } = "";
        public string Target { get; set; } = "";
        public string DateText { get; set; } = "";
    }

    public class AttendanceSummary
    {
        public int Present { get; set; }
        public int Late { get; set; }
        public int Excused { get; set; }
        public int Unexcused { get; set; }
        public int Total => Present + Late + Excused + Unexcused;
        public int Attended => Present + Late;
        public decimal? Rate => Total == 0 ? null : Math.Round(Attended * 100m / Total, 1);
    }

    public class DashboardBase
    {
        public List<LessonRow> Lessons { get; set; } = new();
        public List<NoticeRow> Notices { get; set; } = new();
        public AttendanceSummary Attendance { get; set; } = new();
        public string TodayText { get; set; } = "";
        public int SemesterId { get; set; }
        public string SemesterLabel { get; set; } = "Chưa có học kỳ";
        public decimal? SemesterAvg { get; set; }
        public List<GradeBucket> Buckets { get; set; } = new();
        public List<SubjectStatRow> Subjects { get; set; } = new();
        public List<RecentScoreRow> Recent { get; set; } = new();
    }

    public class TeacherDashboardViewModel : DashboardBase
    {
        public string TeacherName { get; set; } = "";
        public bool Scoped { get; set; }   // true: chỉ tính các lớp có trong thời khóa biểu của giáo viên
        public bool HasTeacherProfile { get; set; }
        public int ClassCount { get; set; }
        public int StudentCount { get; set; }
        public int SubjectCount { get; set; }
        public int MyScoreCount { get; set; }
        public int StudentsWithScores { get; set; }
        public int CompletionPercent { get; set; }
        public List<ClassStatRow> Classes { get; set; } = new();
    }

    public class AdminDashboardViewModel : DashboardBase
    {
        public string AdminName { get; set; } = "";
        public int StudentCount { get; set; }
        public int TeacherCount { get; set; }
        public int ClassCount { get; set; }
        public int SubjectCount { get; set; }
        public int ScoreCount { get; set; }
        public int AdminAccounts { get; set; }
        public int AdminActive { get; set; }
        public int TeacherAccounts { get; set; }
        public int TeacherActive { get; set; }
        public int StudentAccounts { get; set; }
        public int StudentActive { get; set; }
        public List<ClassStatRow> Classes { get; set; } = new();
        public List<AlertRow> Alerts { get; set; } = new();
    }

    public class StudentDashboardViewModel : DashboardBase
    {
        public string AccountName { get; set; } = "";
        public bool HasProfile { get; set; }
        public int? ClassId { get; set; }
        public string StudentCode { get; set; } = "";
        public string FullName { get; set; } = "";
        public string ClassName { get; set; } = "";
        public string SchoolYear { get; set; } = "";
        public int? RankInClass { get; set; }
        public int ClassSize { get; set; }
        public int SubjectCount { get; set; }
        public int ScoreCount { get; set; }
        public string BestSubject { get; set; } = "";
        public string WeakestSubject { get; set; } = "";
        public string Initials { get; set; } = "HS";
        public string Rank => ScoreHelper.Classify(SemesterAvg);
    }

    // ===== Hàm tính toán dùng chung =====
    public static class DashboardHelper
    {
        private static readonly string[] Days =
            { "Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };

        // Thứ 2 = 2 ... Thứ 7 = 7, Chủ nhật = 8 (giống cách thời khóa biểu đang lưu)
        public static int TodayDow(DateTime d) => d.DayOfWeek == DayOfWeek.Sunday ? 8 : (int)d.DayOfWeek + 1;

        // Tiết học hôm nay. teacherUserId / classId: lọc theo giáo viên hoặc lớp; để trống cả hai = toàn trường
        // SỬA: semesterId: chỉ lấy tiết của học kỳ này (null hoặc 0 = không lọc)
        public static List<LessonRow> TodayLessons(DataContext c, int? teacherUserId, int? classId, int? semesterId = null)
        {
            try { return TodayLessonsCore(c, teacherUserId, classId, semesterId); }
            catch (Exception) { return new List<LessonRow>(); }   // bảng thời khóa biểu lệch cấu trúc -> bỏ qua khối này
        }

        private static List<LessonRow> TodayLessonsCore(DataContext c, int? teacherUserId, int? classId, int? semesterId)
        {
            int dow = TodayDow(DateTime.Now);
            if (dow > 7) return new List<LessonRow>();
            var q = c.Timetables.Where(t => t.IsActive == true && t.DayOfWeek == dow);
            if (semesterId.HasValue && semesterId.Value > 0)          // SỬA: lọc theo học kỳ
                q = q.Where(t => t.SemesterID == semesterId.Value);
            if (teacherUserId.HasValue) q = q.Where(t => t.TeacherUserID == teacherUserId.Value);
            if (classId.HasValue) q = q.Where(t => t.ClassID == classId.Value);
            var list = q.OrderBy(t => t.Period).ThenBy(t => t.ClassID).ToList();

            var classNames = c.SchoolGradeClasses.ToDictionary(x => x.ID, x => x.ClassName ?? "");
            var tids = list.Select(t => t.TeacherUserID).Distinct().ToList();
            var teachers = TeacherNames(c, tids);                      // SỬA: lấy họ tên thay vì tên đăng nhập
            return list.Select(t => new LessonRow
            {
                Period = t.Period,
                SubjectName = t.SubjectName,
                ClassName = classNames.TryGetValue(t.ClassID, out var cn) ? cn : "",
                TeacherName = teachers.TryGetValue(t.TeacherUserID, out var tn) ? tn : "",
                Room = t.Room ?? "",
                Note = t.Note ?? ""
            }).ToList();
        }

        // SỬA (hàm mới): họ tên giáo viên theo TeacherUserID; nếu không có hồ sơ thì dùng tên đăng nhập
                // Họ tên giáo viên theo TeacherUserID; nếu không có hồ sơ thì dùng tên đăng nhập
        private static Dictionary<int, string> TeacherNames(DataContext c, List<int> teacherUserIds)
        {
            var result = c.TeacherUsers.Where(u => teacherUserIds.Contains(u.TeacherUserID))
                          .ToDictionary(u => u.TeacherUserID, u => u.TeacherUserName ?? "");
            try
            {
                var ids = teacherUserIds.Select(i => (int?)i).ToList();
                var full = c.Teachers
                    .Where(t => t.TeacherUserID != null && ids.Contains(t.TeacherUserID))
                    .ToList()
                    .GroupBy(t => t.TeacherUserID!.Value)
                    .ToDictionary(g => g.Key, g => g.First().FullName ?? "");
                foreach (var kv in full)
                    if (!string.IsNullOrWhiteSpace(kv.Value)) result[kv.Key] = kv.Value;
            }
            catch (Exception) { /* không đọc được hồ sơ -> giữ tên đăng nhập */ }
            return result;
        }

        // Các lớp giáo viên được phân công theo thời khóa biểu (lỗi/không có -> danh sách rỗng)
        // SỬA: thêm semesterId (tùy chọn) để chỉ tính học kỳ hiện tại
        public static List<int> AssignedClassIds(DataContext c, int teacherUserId, int? semesterId = null)
        {
            try
            {
                var q = c.Timetables.Where(t => t.IsActive == true && t.TeacherUserID == teacherUserId);
                if (semesterId.HasValue && semesterId.Value > 0)
                    q = q.Where(t => t.SemesterID == semesterId.Value);
                return q.Select(t => t.ClassID).Distinct().ToList();
            }
            catch (Exception) { return new List<int>(); }
        }

        // ClassID lưu trên tài khoản học sinh (nếu cột không tồn tại -> null)
        public static int? AccountClassId(DataContext c, int studentUserId)
        {
            try
            {
                return c.StudentUsers.Where(u => u.StudentUserID == studentUserId)
                        .Select(u => u.ClassID).FirstOrDefault();
            }
            catch (Exception) { return null; }
        }

        public static AttendanceSummary AttendanceFor(DataContext c, DateTime from, DateTime to,
            List<int>? classIds = null, int? studentId = null)
        {
            try { return AttendanceCore(c, from, to, classIds, studentId); }
            catch (Exception) { return new AttendanceSummary(); }
        }

        private static AttendanceSummary AttendanceCore(DataContext c, DateTime from, DateTime to,
            List<int>? classIds, int? studentId)
        {
            var q = c.TblAttendances.Where(a => a.AttendanceDate >= from.Date && a.AttendanceDate <= to.Date);
            if (classIds != null) q = q.Where(a => classIds.Contains(a.ClassId));
            if (studentId.HasValue) q = q.Where(a => a.StudentId == studentId.Value);
            var g = q.GroupBy(a => a.Status).Select(x => new { Status = x.Key, N = x.Count() }).ToList();
            int Get(int st) => g.Where(x => x.Status == st).Select(x => x.N).FirstOrDefault();
            return new AttendanceSummary
            {
                Present = Get(AttendanceStatus.Present),
                Late = Get(AttendanceStatus.Late),
                Excused = Get(AttendanceStatus.ExcusedAbsent),
                Unexcused = Get(AttendanceStatus.UnexcusedAbsent)
            };
        }

        // Thông báo gửi tới nhóm tương ứng ("Teacher" / "Student" / "Admin") hoặc "All"
        public static List<NoticeRow> Notices(DataContext c, string? target, int take)
        {
            try { return NoticesCore(c, target, take); }
            catch (Exception) { return new List<NoticeRow>(); }
        }

        private static List<NoticeRow> NoticesCore(DataContext c, string? target, int take)
        {
            return c.Notifications
                .Where(n => target == null || n.TargetType == null || n.TargetType == "All" || n.TargetType == target)
                .OrderByDescending(n => n.CreatedDate)
                .Take(take).ToList()
                .Select(n => new NoticeRow
                {
                    Title = n.Title ?? "",
                    Content = (n.Content ?? "").Length > 110 ? (n.Content ?? "").Substring(0, 110) + "…" : (n.Content ?? ""),
                    Target = n.TargetType switch { "Teacher" => "Giáo viên", "Student" => "Học sinh", "Admin" => "Quản trị", _ => "Tất cả" },
                    DateText = n.CreatedDate.ToString("dd/MM/yyyy")
                }).ToList();
        }

        public static string VnDate(DateTime d) =>
            $"{Days[(int)d.DayOfWeek]}, {d.Day} tháng {d.Month}, {d.Year}";

        public static string Initials(string? name, string fallback)
        {
            if (string.IsNullOrWhiteSpace(name)) return fallback;
            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2) return ($"{parts[^2][0]}{parts[^1][0]}").ToUpper();
            return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpper();
        }

        // Học kỳ hiện tại (IsCurrent), nếu chưa đặt thì lấy học kỳ mới nhất
        public static tblSemester? CurrentSemester(DataContext c) =>
            c.Semesters.FirstOrDefault(s => s.IsCurrent)
            ?? c.Semesters.OrderByDescending(s => s.SchoolYear).ThenByDescending(s => s.SemesterName).FirstOrDefault();

        public static string SemesterLabel(tblSemester? s) =>
            s == null ? "Chưa có học kỳ" : $"{s.SchoolYear} - {s.SemesterName}";

        public static List<ScoreRaw> LoadScores(DataContext c, int semesterId, List<int>? studentIds = null)
        {
            var q = c.Scores.Where(s => s.SemesterID == semesterId);
            if (studentIds != null) q = q.Where(s => studentIds.Contains(s.StudentID));
            return (from s in q
                    join t in c.ScoreTypes on s.ScoreTypeID equals t.ScoreTypeID
                    select new ScoreRaw
                    {
                        ScoreID = s.ScoreID,
                        StudentID = s.StudentID,
                        SubjectID = s.SubjectID,
                        Value = s.ScoreValue,
                        Coef = t.Coefficient
                    }).ToList();
        }

        // TB môn của từng học sinh = SUM(điểm x hệ số) / SUM(hệ số) (giống trang Điểm)
        public static List<SubjectScore> SubjectAverages(IEnumerable<ScoreRaw> rows)
        {
            var list = new List<SubjectScore>();
            foreach (var g in rows.GroupBy(r => new { r.StudentID, r.SubjectID }))
            {
                decimal w = g.Sum(x => (decimal)x.Coef);
                if (w <= 0) continue;
                list.Add(new SubjectScore
                {
                    StudentID = g.Key.StudentID,
                    SubjectID = g.Key.SubjectID,
                    Avg = Math.Round(g.Sum(x => x.Value * x.Coef) / w, 2)
                });
            }
            return list;
        }

        // TB chung của học sinh = trung bình các TB môn
        public static Dictionary<int, decimal> OverallByStudent(List<SubjectScore> subjectAvgs) =>
            subjectAvgs.GroupBy(x => x.StudentID)
                       .ToDictionary(g => g.Key, g => Math.Round(g.Average(x => x.Avg), 2));

        public static decimal? Mean(IEnumerable<decimal> values)
        {
            var l = values.ToList();
            return l.Count == 0 ? null : Math.Round(l.Average(), 2);
        }

        public static List<GradeBucket> Buckets(IEnumerable<decimal> avgs)
        {
            var list = avgs.ToList();
            int total = list.Count;
            var defs = new[]
            {
                ("Giỏi", "bg-success"), ("Khá", "bg-info"), ("Trung bình", "bg-warning"), ("Yếu", "bg-danger")
            };
            var result = new List<GradeBucket>();
            foreach (var (label, css) in defs)
            {
                int n = list.Count(v => ScoreHelper.Classify(v) == label);
                result.Add(new GradeBucket
                {
                    Label = label, Css = css, Count = n,
                    Percent = total == 0 ? 0 : (int)Math.Round(n * 100.0 / total)
                });
            }
            return result;
        }

        public static List<SubjectStatRow> SubjectStats(List<SubjectScore> subjectAvgs, Dictionary<int, string> names)
        {
            return subjectAvgs.GroupBy(x => x.SubjectID)
                .Select(g => new SubjectStatRow
                {
                    Name = names.TryGetValue(g.Key, out var n) ? n : "Môn #" + g.Key,
                    Avg = Math.Round(g.Average(x => x.Avg), 2),
                    StudentCount = g.Select(x => x.StudentID).Distinct().Count()
                })
                .OrderBy(x => x.Name).ToList();
        }

        public static List<ClassStatRow> ClassStats(DataContext c, List<ScoreRaw> raws, Dictionary<int, decimal> overall, List<int>? classIds = null)
        {
            var classes = c.SchoolGradeClasses.Where(x => x.IsActive).OrderBy(x => x.ClassName).ToList();
            if (classIds != null) classes = classes.Where(x => classIds.Contains(x.ID)).ToList();
            var students = c.Students.Where(s => s.IsActive).Select(s => new { s.StudentID, s.ClassID }).ToList();
            var scoreCount = raws.GroupBy(r => r.StudentID).ToDictionary(g => g.Key, g => g.Count());
            var result = new List<ClassStatRow>();
            foreach (var cl in classes)
            {
                var ids = students.Where(s => s.ClassID == cl.ID).Select(s => s.StudentID).ToList();
                result.Add(new ClassStatRow
                {
                    ClassId = cl.ID,
                    ClassName = cl.ClassName ?? "",
                    SchoolYear = cl.SchoolYear ?? "",
                    StudentCount = ids.Count,
                    ScoreCount = ids.Sum(id => scoreCount.TryGetValue(id, out var k) ? k : 0),
                    Avg = Mean(ids.Where(overall.ContainsKey).Select(id => overall[id]))
                });
            }
            return result;
        }

        public static List<RecentScoreRow> Recent(DataContext c, int take, int? studentId = null, int? teacherId = null)
        {
            var q = c.Scores
                .Include(s => s.Student).ThenInclude(st => st!.SchoolGradeClass)
                .Include(s => s.Subject)
                .Include(s => s.ScoreType)
                .AsQueryable();
            if (studentId.HasValue) q = q.Where(s => s.StudentID == studentId.Value);
            if (teacherId.HasValue) q = q.Where(s => s.TeacherID == teacherId.Value);
            return q.OrderByDescending(s => s.UpdatedDate).ThenByDescending(s => s.ScoreID)
                .Take(take).ToList()
                .Select(s => new RecentScoreRow
                {
                    StudentName = s.Student?.FullName ?? "",
                    StudentCode = s.Student?.StudentCode ?? "",
                    ClassName = s.Student?.SchoolGradeClass?.ClassName ?? "",
                    SubjectName = s.Subject?.SubjectName ?? "",
                    TypeName = s.ScoreType?.TypeName ?? "",
                    Value = s.ScoreValue,
                    DateText = s.UpdatedDate?.ToString("dd/MM/yyyy") ?? ""
                }).ToList();
        }
    }
}