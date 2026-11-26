using aznews.Models;
using aznews.Areas.Admin.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class RegisterController : Controller
    {
        private readonly DataContext _context;
        public RegisterController(DataContext context)
        {
            _context = context;
        }

        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Index(AdminUser auser)
        {
            if (auser == null) return NotFound();

            if (string.IsNullOrWhiteSpace(auser.AdminUserName) || string.IsNullOrEmpty(auser.Password))
            {
                Functions.Message = "Vui lòng nhập tên đăng nhập và mật khẩu!";
                return RedirectToAction("Index", "Register");
            }

            // Kiểm tra xem tên đăng nhập đã tồn tại chưa
            var check = _context.AdminUsers.FirstOrDefault(u => u.AdminUserName == auser.AdminUserName);
            if (check != null)
            {
                Functions.Message = "Username already exists";
                return RedirectToAction("Index", "Register");
            }

            // Nếu chưa tồn tại thì tiến hành thêm mới
            Functions.Message = string.Empty;
            auser.Password = Functions.MD5Password(auser.Password);
            auser.IsActive = true; // xóa dòng này nếu AdminUser không có property IsActive
            _context.AdminUsers.Add(auser);
            _context.SaveChanges();

            return RedirectToAction("Index", "Login");
        }
    }
}