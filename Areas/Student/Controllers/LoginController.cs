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

            if (check.IsActive == false)
            {
                Functions.Message = LockedMessage(check.StudentUserID);
                user.Password = null;
                return View(user);
            }

            // Đăng nhập thành công
            Functions.Message = string.Empty;
            Functions.StudentUserID = check.StudentUserID;
            Functions.StudentUserName = check.StudentUserName ?? string.Empty;
            Functions.StudentEmail = check.Email ?? string.Empty;

            return RedirectToAction("Index", "Home");
        }

        // Giải thích vì sao tài khoản chưa đăng nhập được: chờ duyệt / bị từ chối / bị khóa
        private string LockedMessage(int studentUserId)
        {
            try
            {
                var reg = _context.StudentRegistrations
                    .Where(r => r.StudentUserID == studentUserId)
                    .OrderByDescending(r => r.SubmittedDate)
                    .FirstOrDefault();
                if (reg != null && reg.Status == RegStatus.Pending)
                    return "Tài khoản đang chờ quản trị viên duyệt hồ sơ. Vui lòng quay lại sau khi được duyệt.";
                if (reg != null && reg.Status == RegStatus.Rejected)
                    return "Yêu cầu đăng ký bị từ chối" +
                           (string.IsNullOrWhiteSpace(reg.RejectReason) ? "." : ": " + reg.RejectReason + ".") +
                           " Vui lòng liên hệ quản trị viên.";
            }
            catch (Exception) { /* bảng đăng ký chưa có -> dùng thông báo mặc định */ }
            return "Tài khoản đã bị khóa. Vui lòng liên hệ quản trị viên!";
        }
    }
}