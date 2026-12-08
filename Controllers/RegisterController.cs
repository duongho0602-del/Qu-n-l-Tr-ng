using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace aznews.Controllers
{
    public class RegisterController : Controller
    {
        private readonly DataContext _context;
        public RegisterController(DataContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View(new TeacherRegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(TeacherRegisterViewModel vm)
        {
            vm.UserName = vm.UserName?.Trim();
            vm.Email = vm.Email?.Trim();
            vm.FullName = string.Join(' ', (vm.FullName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
            vm.Phone = vm.Phone?.Trim();
            vm.TeacherCode = string.IsNullOrWhiteSpace(vm.TeacherCode) ? null : vm.TeacherCode.Trim();

            int? linkedTeacherId = null;

            if (ModelState.IsValid)
            {
                if (_context.TeacherUsers.Any(u => u.TeacherUserName == vm.UserName))
                    ModelState.AddModelError(nameof(vm.UserName), "Tên đăng nhập đã tồn tại");

                if (vm.Gender != "Nam" && vm.Gender != "Nữ" && vm.Gender != "Khác")
                    ModelState.AddModelError(nameof(vm.Gender), "Giới tính không hợp lệ");

                if (vm.DateOfBirth.HasValue)
                {
                    if (vm.DateOfBirth.Value > DateTime.Today.AddYears(-18))
                        ModelState.AddModelError(nameof(vm.DateOfBirth), "Giáo viên phải đủ 18 tuổi trở lên");
                    else if (vm.DateOfBirth.Value < DateTime.Today.AddYears(-80))
                        ModelState.AddModelError(nameof(vm.DateOfBirth), "Ngày sinh không hợp lệ");
                }

                // Liên kết hồ sơ giáo viên có sẵn bằng mã giáo viên
                if (vm.TeacherCode != null)
                {
                    var profile = _context.Teachers.FirstOrDefault(t => t.TeacherCode == vm.TeacherCode);
                    if (profile == null)
                    {
                        ModelState.AddModelError(nameof(vm.TeacherCode),
                            "Không tìm thấy hồ sơ giáo viên có mã này. Hãy kiểm tra lại, hoặc để trống nếu bạn chưa có hồ sơ.");
                    }
                    else if (profile.TeacherUserID != null)
                    {
                        ModelState.AddModelError(nameof(vm.TeacherCode),
                            "Hồ sơ này đã được liên kết với một tài khoản khác. Vui lòng liên hệ quản trị viên nếu có nhầm lẫn.");
                    }
                    else if (SafePendingLinkExists(profile.TeacherID))
                    {
                        ModelState.AddModelError(nameof(vm.TeacherCode),
                            "Hồ sơ này đang có một yêu cầu liên kết khác chờ duyệt.");
                    }
                    else
                    {
                        linkedTeacherId = profile.TeacherID;
                    }
                }
            }

            if (!ModelState.IsValid)
                return View(vm);

            try
            {
                using var tx = _context.Database.BeginTransaction();

                // Tài khoản được tạo ở trạng thái KHÓA cho tới khi quản trị viên duyệt
                var user = new TeacherUser
                {
                    TeacherUserName = vm.UserName,
                    Email = vm.Email,
                    Password = Functions.MD5Password(vm.Password),
                    IsActive = false
                };
                _context.TeacherUsers.Add(user);
                _context.SaveChanges();

                var reg = new TeacherRegistration
                {
                    TeacherUserID = user.TeacherUserID,
                    FullName = vm.FullName!,
                    TeacherCode = vm.TeacherCode,
                    Gender = vm.Gender,
                    DateOfBirth = vm.DateOfBirth,
                    Phone = vm.Phone,
                    Address = string.IsNullOrWhiteSpace(vm.Address) ? null : vm.Address.Trim(),
                    Specialization = vm.Specialization?.Trim(),
                    Note = string.IsNullOrWhiteSpace(vm.Note) ? null : vm.Note.Trim(),
                    LinkedTeacherID = linkedTeacherId,
                    Status = RegStatus.Pending,
                    SubmittedDate = DateTime.Now
                };
                _context.TeacherRegistrations.Add(reg);
                _context.SaveChanges();
                tx.Commit();

                NotifyAdmin(user.TeacherUserID, vm, linkedTeacherId.HasValue);
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Không thể gửi yêu cầu đăng ký lúc này. Vui lòng thử lại sau hoặc liên hệ quản trị viên.");
                return View(vm);
            }

            TempData["RegUser"] = vm.UserName;
            TempData["RegName"] = vm.FullName;
            return RedirectToAction("Submitted");
        }

        public IActionResult Submitted()
        {
            ViewBag.UserName = TempData["RegUser"] as string ?? "";
            ViewBag.FullName = TempData["RegName"] as string ?? "";
            return View();
        }

        private bool SafePendingLinkExists(int teacherId)
        {
            try
            {
                return _context.TeacherRegistrations
                    .Any(r => r.LinkedTeacherID == teacherId && r.Status == RegStatus.Pending);
            }
            catch (Exception) { return false; }
        }

        // Gửi thông báo tới Admin (không làm hỏng đăng ký nếu bảng thông báo lệch cấu trúc)
        private void NotifyAdmin(int teacherUserId, TeacherRegisterViewModel vm, bool linked)
        {
            try
            {
                string title = "Yêu cầu duyệt tài khoản giáo viên mới";
                string content = $"Giáo viên {vm.FullName} (tài khoản {vm.UserName}) vừa đăng ký" +
                                 (linked ? $" và liên kết hồ sơ mã {vm.TeacherCode}" : ", chưa liên kết hồ sơ có sẵn") +
                                 ". Vui lòng kiểm tra tại mục Duyệt tài khoản GV.";
                _context.Database.ExecuteSqlInterpolated(
                    $@"INSERT INTO tblNotification (Title, Content, TargetType, SenderType, SenderID)
                       VALUES ({title}, {content}, {"Admin"}, {"TEACHER"}, {teacherUserId})");
            }
            catch (Exception) { /* bỏ qua: yêu cầu vẫn hiện trong mục Duyệt tài khoản GV */ }
        }
    }
}
