using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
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
        public ActionResult Index(TeacherUser tuser)
        {
            if (tuser == null) return NotFound();

            var check = _context.TeacherUsers.Where(u => u.TeacherUserName == tuser.TeacherUserName).FirstOrDefault();
            if (check != null)
            {
                Functions.Message = "Username already exists";
                return RedirectToAction("Index", "Register");
            }

            Functions.Message = string.Empty;
            tuser.Password = Functions.MD5Password(tuser.Password);
            _context.TeacherUsers.Add(tuser);
            _context.SaveChanges();
            
            return RedirectToAction("Index", "Login");
        }
    }
}