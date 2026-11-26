using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Areas.Student.Controllers
{
    [Area("Student")]
    public class SubjectController : Controller
    {
        private readonly DataContext _context;

        public SubjectController(DataContext context)
        {
            _context = context;
        }

        // Học sinh xem các môn học đang giảng dạy
        public IActionResult Index()
        {
            if (!Functions.IsStudentLogin())
                return RedirectToAction("Index", "Login");

            var list = _context.Subjects
                .Where(s => s.IsActive)
                .OrderBy(s => s.SubjectName)
                .ToList();
            return View(list);
        }
    }
}
