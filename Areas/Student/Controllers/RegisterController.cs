using aznews.Areas.Student.Models;
using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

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

        public IActionResult Index()
        {
            LoadClasses();
            return View(new StudentRegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(StudentRegisterViewModel vm)
        {
            vm.UserName = vm.UserName?.Trim();
            vm.Email = vm.Email?.Trim();
            vm.FullName = string.Join(' ', (vm.FullName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
            vm.Phone = string.IsNullOrWhiteSpace(vm.Phone) ? null : vm.Phone.Trim();
            vm.StudentCode = string.IsNullOrWhiteSpace(vm.StudentCode) ? null : vm.StudentCode.Trim();

            int? linkedStudentId = null;

            if (ModelState.IsValid)
            {
                if (_context.StudentUsers.Any(u => u.StudentUserName == vm.UserName))
                    ModelState.AddModelError(nameof(vm.UserName), "Tên đăng nhập đã tồn tại");

                if (vm.Gender != "Nam" && vm.Gender != "Nữ" && vm.Gender != "Khác")
                    ModelState.AddModelError(nameof(vm.Gender), "Giới tính không hợp lệ");

                if (vm.DateOfBirth.HasValue)
                {
                    if (vm.DateOfBirth.Value > DateTime.Today.AddYears(-5))
                        ModelState.AddModelError(nameof(vm.DateOfBirth), "Học sinh phải từ 5 tuổi trở lên");
                    else if (vm.DateOfBirth.Value < DateTime.Today.AddYears(-30))
                        ModelState.AddModelError(nameof(vm.DateOfBirth), "Ngày sinh không hợp lệ");
                }

                if (!_context.SchoolGradeClasses.Any(c => c.ID == vm.ClassID && c.IsActive))
                    ModelState.AddModelError(nameof(vm.ClassID), "Lớp đã chọn không tồn tại hoặc đã ngưng hoạt động");

                // Liên kết hồ sơ học sinh có sẵn bằng mã học sinh
                if (vm.StudentCode != null)
                {
                    var profile = _context.Students.FirstOrDefault(s => s.StudentCode == vm.StudentCode);
                    if (profile == null)
                    {
                        ModelState.AddModelError(nameof(vm.StudentCode),
                            "Không tìm thấy hồ sơ học sinh có mã này. Hãy kiểm tra lại, hoặc để trống nếu bạn chưa có hồ sơ.");
                    }
                    else if (profile.StudentUserID != null)
                    {
                        ModelState.AddModelError(nameof(vm.StudentCode),
                            "Hồ sơ này đã được liên kết với một tài khoản khác. Vui lòng liên hệ quản trị viên nếu có nhầm lẫn.");
                    }
                    else if (SafePendingLinkExists(profile.StudentID))
                    {
                        ModelState.AddModelError(nameof(vm.StudentCode),
                            "Hồ sơ này đang có một yêu cầu liên kết khác chờ duyệt.");
                    }
                    else
                    {
                        linkedStudentId = profile.StudentID;
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                LoadClasses();
                return View(vm);
            }

            try
            {
                using var tx = _context.Database.BeginTransaction();

                // Tài khoản được tạo ở trạng thái KHÓA cho tới khi quản trị viên duyệt
                var user = new StudentUser
                {
                    StudentUserName = vm.UserName,
                    Email = vm.Email,
                    Password = Functions.MD5Password(vm.Password),
                    IsActive = false,
                    ClassID = vm.ClassID
                };
                _context.StudentUsers.Add(user);
                _context.SaveChanges();

                var reg = new StudentRegistration
                {
                    StudentUserID = user.StudentUserID,
                    FullName = vm.FullName!,
                    StudentCode = vm.StudentCode,
                    Gender = vm.Gender,
                    DateOfBirth = vm.DateOfBirth,
                    Phone = vm.Phone,
                    Address = string.IsNullOrWhiteSpace(vm.Address) ? null : vm.Address.Trim(),
                    ClassID = vm.ClassID,
                    Note = string.IsNullOrWhiteSpace(vm.Note) ? null : vm.Note.Trim(),
                    LinkedStudentID = linkedStudentId,
                    Status = RegStatus.Pending,
                    SubmittedDate = DateTime.Now
                };
                _context.StudentRegistrations.Add(reg);
                _context.SaveChanges();
                tx.Commit();

                NotifyAdmin(user.StudentUserID, vm, linkedStudentId.HasValue);
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Không thể gửi yêu cầu đăng ký lúc này. Vui lòng thử lại sau hoặc liên hệ quản trị viên.");
                LoadClasses();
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

        // Danh sách lớp đang hoạt động cho ô chọn lớp
        private void LoadClasses()
        {
            ViewBag.ClassList = _context.SchoolGradeClasses
                .Where(c => c.IsActive)
                .OrderByDescending(c => c.SchoolYear).ThenBy(c => c.GradeName).ThenBy(c => c.ClassName)
                .Select(c => new SelectListItem
                {
                    Value = c.ID.ToString(),
                    Text = (c.ClassName ?? "") + " - " + (c.SchoolYear ?? "")
                })
                .ToList();
        }

        private bool SafePendingLinkExists(int studentId)
        {
            try
            {
                return _context.StudentRegistrations
                    .Any(r => r.LinkedStudentID == studentId && r.Status == RegStatus.Pending);
            }
            catch (Exception) { return false; }
        }

        // Gửi thông báo tới Admin (không làm hỏng đăng ký nếu bảng thông báo lệch cấu trúc)
        private void NotifyAdmin(int studentUserId, StudentRegisterViewModel vm, bool linked)
        {
            try
            {
                string title = "Yêu cầu duyệt tài khoản học sinh mới";
                string content = $"Học sinh {vm.FullName} (tài khoản {vm.UserName}) vừa đăng ký" +
                                 (linked ? $" và liên kết hồ sơ mã {vm.StudentCode}" : ", chưa liên kết hồ sơ có sẵn") +
                                 ". Vui lòng kiểm tra tại mục Duyệt tài khoản HS.";
                _context.Database.ExecuteSqlInterpolated(
                    $@"INSERT INTO tblNotification (Title, Content, TargetType, SenderType, SenderID)
                       VALUES ({title}, {content}, {"Admin"}, {"STUDENT"}, {studentUserId})");
            }
            catch (Exception) { /* bỏ qua: yêu cầu vẫn hiện trong mục Duyệt tài khoản HS */ }
        }
    }
}
