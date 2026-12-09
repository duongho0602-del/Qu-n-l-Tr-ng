using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Areas.Student.Controllers
{
    [Area("Student")]
    public class TimetableController : Controller
    {
        private readonly DataContext _db;
        public TimetableController(DataContext db) { _db = db; }

        // /Student/Timetable  -> lịch của lớp học sinh đang đăng nhập
        // /Student/Timetable?classId=15 -> test nhanh
        public IActionResult Index(int? classId)
        {
            int cid = classId ?? 0;

            if (cid <= 0)
            {
                int studentId = Functions.StudentUserID;
                if (studentId <= 0)
                    return RedirectToAction("Index", "Login", new { area = "" });

                // Lấy lớp từ hồ sơ học sinh (tblStudent) nối qua StudentUserID
                cid = _db.Students
                         .Where(s => s.StudentUserID == studentId)
                         .Select(s => s.ClassID)
                         .FirstOrDefault() ?? 0;

                // Dự phòng: lấy từ bảng tài khoản nếu hồ sơ chưa có lớp
                if (cid <= 0)
                {
                    var student = _db.StudentUsers.FirstOrDefault(s => s.StudentUserID == studentId);
                    cid = student?.ClassID ?? 0;
                }
            }

            // Học kỳ: ưu tiên học kỳ đang chọn ở thanh trên (Session),
            // nếu chưa chọn thì lấy học kỳ hiện hành / học kỳ chứa ngày hôm nay
            var selId = HttpContext.Session.GetInt32("SemesterID");
            var sem = (selId != null ? _db.Semesters.FirstOrDefault(s => s.SemesterID == selId) : null)
                   ?? _db.Semesters.FirstOrDefault(s => s.IsCurrent)
                   ?? _db.Semesters.FirstOrDefault(s =>
                          s.StartDate <= DateTime.Today && DateTime.Today <= s.EndDate);

            if (sem == null)
            {
                ViewBag.SemesterText = "Chưa có học kỳ hiện tại";
                ViewBag.Teachers = new Dictionary<int, string>();
                return View(new List<aznews.Areas.Admin.Models.tblTimetable>());
            }

            var list = _db.Timetables
                .Where(t => t.ClassID == cid
                         && t.IsActive == true
                         && t.SemesterID == sem.SemesterID)
                .OrderBy(t => t.DayOfWeek).ThenBy(t => t.Period)
                .ToList();

            // Họ tên giáo viên (không có hồ sơ thì dùng tên đăng nhập)
            var teacherIds = list.Select(t => t.TeacherUserID).Distinct().ToList();
            var profiles = _db.Teachers
                .Where(t => t.TeacherUserID != null && teacherIds.Contains(t.TeacherUserID.Value))
                .ToList();
            ViewBag.Teachers = _db.TeacherUsers
                .Where(u => teacherIds.Contains(u.TeacherUserID)).ToList()
                .ToDictionary(u => u.TeacherUserID,
                    u => profiles.FirstOrDefault(p => p.TeacherUserID == u.TeacherUserID)?.FullName
                         ?? u.TeacherUserName ?? "");

            // Có kèm ID học kỳ và lớp để kiểm tra; xóa phần "(ID ...)" khi đã chạy đúng
            var className = _db.SchoolGradeClasses.Where(c => c.ID == cid).Select(c => c.ClassName).FirstOrDefault();
            ViewBag.SemesterText = $"{sem.SemesterName} - {sem.SchoolYear}" +
                                   (string.IsNullOrEmpty(className) ? "" : $" - Lớp {className}");
            return View(list);
        }
    }
}