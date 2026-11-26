using aznews.Areas.Student.Models;
using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Areas.Student.Controllers
{
    [Area("Student")]
    public class LoginController : Controller
    {
        private readonly DataContext _context;
        public LoginController(DataContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Index(StudentUser user)
        {
            if (user == null) return NotFound();

            if (string.IsNullOrEmpty(user.StudentUserName) || string.IsNullOrEmpty(user.Password))
            {
                Functions.Message = "Vui lòng nhập tên đăng nhập và mật khẩu!";
                return View(user);
            }

            // Mã hóa mật khẩu người dùng nhập vào để so sánh
            string pw = Functions.MD5Password(user.Password);

            var check = _context.StudentUsers
                .Where(u => u.StudentUserName == user.StudentUserName && u.Password == pw)
                .FirstOrDefault();

            if (check == null)
            {
                Functions.Message = "Invalid username and password!";
                user.Password = null; // không trả lại mật khẩu cho form
                return View(user);
            }

            // Đăng nhập thành công
            Functions.Message = string.Empty;
            Functions.StudentUserID = check.StudentUserID;
            Functions.StudentUserName = check.StudentUserName ?? string.Empty;
            Functions.StudentEmail = check.Email ?? string.Empty;

            return RedirectToAction("Index", "Home");
        }
    }
}