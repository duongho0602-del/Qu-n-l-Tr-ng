using aznews.Areas.Admin.Models;
using aznews.Models;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
    public class TimetableController : Controller
    {
        private readonly DataContext _db;
        public TimetableController(DataContext db) { _db = db; }

        // Test: /Timetable?teacherId=2
        public IActionResult Index(int? teacherId)
        {
            teacherId ??= HttpContext.Session.GetInt32("TeacherUserID");
            if (teacherId == null)
                return RedirectToAction("Index", "Login");

            var list = _db.Timetables
                .Where(t => t.TeacherUserID == teacherId && t.IsActive == true)
                .OrderBy(t => t.DayOfWeek).ThenBy(t => t.Period)
                .ToList();

            // Lấy tên lớp một lần cho tất cả ClassID liên quan
            var classIds = list.Select(t => t.ClassID).Distinct().ToList();

            var classNames = _db.SchoolGradeClasses      // đổi nếu DbSet tên khác
                .Where(c => classIds.Contains(c.ID))
                .ToDictionary(c => c.ID, c => c.ClassName);

            foreach (var t in list)
            {
                t.ClassName = classNames.TryGetValue(t.ClassID, out var name)
                    ? name
                    : $"Lớp {t.ClassID}";
            }

            return View(list);
        }
    }
}