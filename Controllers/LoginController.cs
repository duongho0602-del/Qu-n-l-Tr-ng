using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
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
        public ActionResult Index(TeacherUser user)
        {
            if (user == null) return NotFound();

            if (string.IsNullOrEmpty(user.TeacherUserName) || string.IsNullOrEmpty(user.Password))
            {
                Functions.Message = "Vui lòng nhập tên đăng nhập và mật khẩu!";
                return RedirectToAction("Index", "Login");
            }

            // Mã hóa mật khẩu người dùng nhập vào để so sánh
            string pw = Functions.MD5Password(user.Password);

            // IsActive != false: tài khoản bị khóa (Ngưng) thì không đăng nhập được
            var check = _context.TeacherUsers
                .Where(u => u.TeacherUserName == user.TeacherUserName
                         && u.Password == pw
                         && u.IsActive != false)
                .FirstOrDefault();

            if (check == null)
            {
                Functions.Message = "Sai tên đăng nhập, mật khẩu hoặc tài khoản đã bị khóa!";
                return RedirectToAction("Index", "Login");
            }

            Functions.Message = string.Empty;
            Functions.TeacherUserID = check.TeacherUserID;
            Functions.TeacherUserName = check.TeacherUserName ?? string.Empty;
            Functions.TeacherEmail = check.Email ?? string.Empty;
            var teacher = _context.Teachers.FirstOrDefault(t => t.TeacherUserID == check.TeacherUserID);
            Functions.TeacherFullName = !string.IsNullOrEmpty(teacher?.FullName)
                ? teacher!.FullName!
                : check.TeacherUserName ?? string.Empty;
            HttpContext.Session.SetString("TeacherFullName", Functions.TeacherFullName);

            // Lưu vào Session (đã bật trong Program.cs)
            HttpContext.Session.SetInt32("TeacherUserID", check.TeacherUserID);

            return RedirectToAction("Index", "Home");
        }
    }
}