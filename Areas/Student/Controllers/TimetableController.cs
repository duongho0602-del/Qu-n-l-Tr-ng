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
        // /Student/Timetable?classId=6 -> test nhanh
        public IActionResult Index(int? classId)
        {
            int cid = classId ?? 0;

            if (cid <= 0)
            {
                // SỬA: đổi cho đúng cách lưu đăng nhập học sinh của bạn
                int studentId = Functions.StudentUserID;
                if (studentId <= 0)
                    return RedirectToAction("Index", "Login", new { area = "" });

                var student = _db.StudentUsers.FirstOrDefault(s => s.StudentUserID == studentId);
                cid = student?.ClassID ?? 0;   // SỬA: đúng tên cột lớp trong StudentUser
            }

            var list = _db.Timetables
                .Where(t => t.ClassID == cid && t.IsActive == true)
                .OrderBy(t => t.DayOfWeek).ThenBy(t => t.Period)
                .ToList();

            // Tên giáo viên để hiện trong từng ô
            var teacherIds = list.Select(t => t.TeacherUserID).Distinct().ToList();
            ViewBag.Teachers = _db.TeacherUsers
                .Where(u => teacherIds.Contains(u.TeacherUserID))
                .ToDictionary(u => u.TeacherUserID, u => u.TeacherUserName ?? "");

            return View(list);
        }
    }
}