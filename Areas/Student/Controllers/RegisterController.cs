using aznews.Areas.Student.Models;
using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Areas.Student.Controllers
{
    [Area("Student")]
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
        public ActionResult Index(StudentUser suser)
        {
            if (suser == null) return NotFound();

            if (string.IsNullOrWhiteSpace(suser.StudentUserName) || string.IsNullOrEmpty(suser.Password))
            {
                Functions.Message = "Vui lòng nhập tên đăng nhập và mật khẩu!";
                return RedirectToAction("Index", "Register");
            }

            var check = _context.StudentUsers.FirstOrDefault(u => u.StudentUserName == suser.StudentUserName);
            if (check != null)
            {
                Functions.Message = "Username already exists";
                return RedirectToAction("Index", "Register");
            }

            Functions.Message = string.Empty;
            suser.Password = Functions.MD5Password(suser.Password);
            suser.IsActive = true;
            _context.StudentUsers.Add(suser);
            _context.SaveChanges();

            return RedirectToAction("Index", "Login");
        }
    }
}