using aznews.Models;
using aznews.Areas.Admin.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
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
        public ActionResult Index(AdminUser user)
        {
            if (user == null) return NotFound();

            if (string.IsNullOrEmpty(user.AdminUserName) || string.IsNullOrEmpty(user.Password))
            {
                Functions.Message = "Vui lòng nhập tên đăng nhập và mật khẩu!";
                return RedirectToAction("Index", "Login");
            }

            // Mã hóa mật khẩu người dùng nhập vào để so sánh
            string pw = Functions.MD5Password(user.Password);

            var check = _context.AdminUsers
                .Where(u => u.AdminUserName == user.AdminUserName && u.Password == pw)
                .FirstOrDefault();

            if (check == null)
            {
                Functions.Message = "Invalid username and password!";
                return RedirectToAction("Index", "Login");
            }

            Functions.Message = string.Empty;
            Functions.AdminUserID = check.AdminUserID;
            Functions.AdminUserName = check.AdminUserName ?? string.Empty;
            Functions.AdminEmail = check.Email ?? string.Empty;

            // THÊM: lưu Session để bộ lọc [AuthorizeRole("Admin")] nhận ra
            HttpContext.Session.SetString("Role", "Admin");
            HttpContext.Session.SetInt32("AdminUserID", check.AdminUserID);

            return RedirectToAction("Index", "Home");
        }
    }
}