using aznews.Areas.Admin.Models;
using aznews.Models;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
    public class TimetableController : Controller
    {
        private readonly DataContext _db;
        public TimetableController(DataContext db) { _db = db; }

        public IActionResult Index(int? teacherId)
        {
            teacherId ??= HttpContext.Session.GetInt32("TeacherUserID");
            if (teacherId == null)
                return RedirectToAction("Index", "Login");

            // Học kỳ hiện tại; nếu chưa đặt thì lấy học kỳ chứa ngày hôm nay
            var sem = _db.Semesters.FirstOrDefault(s => s.IsCurrent)
                   ?? _db.Semesters.FirstOrDefault(s =>
                          s.StartDate <= DateTime.Today && DateTime.Today <= s.EndDate);

            if (sem == null)
            {
                ViewBag.SemesterText = "Chưa có học kỳ hiện tại";
                return View(new List<tblTimetable>());
            }

            var list = _db.Timetables
                .Where(t => t.TeacherUserID == teacherId
                         && t.IsActive == true
                         && t.SemesterID == sem.SemesterID)
                .OrderBy(t => t.DayOfWeek).ThenBy(t => t.Period)
                .ToList();

            var classIds = list.Select(t => t.ClassID).Distinct().ToList();

            var classNames = _db.SchoolGradeClasses
                .Where(c => classIds.Contains(c.ID))
                .ToDictionary(c => c.ID, c => c.ClassName);

            foreach (var t in list)
            {
                t.ClassName = classNames.TryGetValue(t.ClassID, out var name)
                    ? name
                    : $"Lớp {t.ClassID}";
            }

            ViewBag.SemesterText = $"{sem.SemesterName} - {sem.SchoolYear}";
            return View(list);
        }
    }
}