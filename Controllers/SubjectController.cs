using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
    public class SubjectController : Controller
    {
        private readonly DataContext _context;

        public SubjectController(DataContext context)
        {
            _context = context;
        }

        // Giáo viên xem danh sách môn học (việc thêm/sửa/xóa môn do Admin quản lý)
        public IActionResult Index()
        {
            if (!Functions.IsTeacherLogin())
                return RedirectToAction("Index", "Login");

            var list = _context.Subjects.OrderBy(s => s.SubjectCode).ToList();
            return View(list);
        }
    }
}
