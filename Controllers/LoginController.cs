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

            var check = _context.TeacherUsers
                .Where(u => u.TeacherUserName == user.TeacherUserName && u.Password == pw)
                .FirstOrDefault();

            if (check == null)
            {
                Functions.Message = "Invalid username and password!";
                return RedirectToAction("Index", "Login");
            }

            if (check.IsActive == false)
            {
                Functions.Message = LockedMessage(check.TeacherUserID);
                return RedirectToAction("Index", "Login");
            }

            // Đăng nhập thành công, gán giá trị vào biến tĩnh của Functions
            Functions.Message = string.Empty;
            Functions.TeacherUserID = check.TeacherUserID;
            Functions.TeacherUserName = check.TeacherUserName ?? string.Empty;
            Functions.TeacherEmail = check.Email ?? string.Empty;

            // THÊM: họ tên thật từ hồ sơ giáo viên (không có hồ sơ thì dùng tên đăng nhập)
            var teacher = _context.Teachers.FirstOrDefault(t => t.TeacherUserID == check.TeacherUserID);
            Functions.TeacherFullName = !string.IsNullOrEmpty(teacher?.FullName)
                ? teacher!.FullName!
                : check.TeacherUserName ?? string.Empty;

            // Lưu thêm vào Session (đã bật trong Program.cs)
            HttpContext.Session.SetInt32("TeacherUserID", check.TeacherUserID);

            return RedirectToAction("Index", "Home");
        }

        // Giải thích vì sao tài khoản chưa đăng nhập được: chờ duyệt / bị từ chối / bị khóa
        private string LockedMessage(int teacherUserId)
        {
            try
            {
                var reg = _context.TeacherRegistrations
                    .Where(r => r.TeacherUserID == teacherUserId)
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