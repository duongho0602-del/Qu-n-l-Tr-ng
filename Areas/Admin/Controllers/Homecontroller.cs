using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HomeController : Controller
    {
        private readonly DataContext _context;
        public HomeController(DataContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            // Kiểm tra nếu chưa đăng nhập thì tự động chuyển về trang Login
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var sem = DashboardHelper.CurrentSemester(_context);
            var vm = new AdminDashboardViewModel
            {
                AdminName = Functions.AdminUserName,
                TodayText = DashboardHelper.VnDate(DateTime.Now),
                SemesterId = sem?.SemesterID ?? 0,
                SemesterLabel = DashboardHelper.SemesterLabel(sem),
                StudentCount = _context.Students.Count(s => s.IsActive),
                TeacherCount = _context.Teachers.Count(),
                ClassCount = _context.SchoolGradeClasses.Count(c => c.IsActive),
                SubjectCount = _context.Subjects.Count(s => s.IsActive),
                ScoreCount = _context.Scores.Count(),
                AdminAccounts = _context.AdminUsers.Count(),
                AdminActive = _context.AdminUsers.Count(u => u.IsActive == true),
                TeacherAccounts = _context.TeacherUsers.Count(),
                TeacherActive = _context.TeacherUsers.Count(u => u.IsActive == true),
                StudentAccounts = _context.StudentUsers.Count(),
                StudentActive = _context.StudentUsers.Count(u => u.IsActive == true)
            };

            var raws = DashboardHelper.LoadScores(_context, vm.SemesterId);
            var subjAvgs = DashboardHelper.SubjectAverages(raws);
            var overall = DashboardHelper.OverallByStudent(subjAvgs);
            vm.SemesterAvg = DashboardHelper.Mean(overall.Values);
            vm.Buckets = DashboardHelper.Buckets(overall.Values);

            var names = _context.Subjects.ToDictionary(s => s.SubjectID, s => s.SubjectName ?? "");
            vm.Subjects = DashboardHelper.SubjectStats(subjAvgs, names);
            vm.Classes = DashboardHelper.ClassStats(_context, raws, overall);
            vm.Recent = DashboardHelper.Recent(_context, 6);

            // Tiết học, chuyên cần hôm nay và thông báo gần đây (toàn trường)
            // SỬA: truyền học kỳ hiện tại để không lẫn tiết của học kỳ khác
            vm.Lessons = DashboardHelper.TodayLessons(_context, null, null, vm.SemesterId);
            vm.Attendance = DashboardHelper.AttendanceFor(_context, DateTime.Today, DateTime.Today);
            vm.Notices = _context.Notifications
                .OrderByDescending(n => n.CreatedDate).Take(4).ToList()
                .Select(n => new NoticeRow
                {
                    Title = n.Title ?? "",
                    Content = (n.Content ?? "").Length > 110 ? (n.Content ?? "").Substring(0, 110) + "…" : (n.Content ?? ""),
                    Target = n.TargetType switch { "Teacher" => "Giáo viên", "Student" => "Học sinh", "Admin" => "Quản trị", _ => "Tất cả" },
                    DateText = n.CreatedDate.ToString("dd/MM/yyyy")
                }).ToList();

            // Cảnh báo dữ liệu cần xử lý
            int stuAccNoProfile = _context.StudentUsers
                .Count(u => !_context.Students.Any(s => s.StudentUserID == u.StudentUserID));
            int stuNoAccount = _context.Students.Count(s => s.IsActive && s.StudentUserID == null);
            int stuNoClass = _context.Students.Count(s => s.IsActive && s.ClassID == null);
            int teaAccNoProfile = _context.TeacherUsers
                .Count(u => !_context.Teachers.Any(t => t.TeacherUserID == u.TeacherUserID));
            int emptyClass = vm.Classes.Count(c => c.StudentCount == 0);

            void Add(string text, int count, string link)
            {
                if (count > 0) vm.Alerts.Add(new AlertRow { Text = text, Count = count, Link = link });
            }
            Add("Tài khoản học sinh chưa liên kết hồ sơ (không xem được điểm)", stuAccNoProfile, "/Admin/Score/Index");
            Add("Hồ sơ học sinh chưa gắn tài khoản đăng nhập", stuNoAccount, "/Admin/Score/Index");
            Add("Học sinh chưa được xếp lớp", stuNoClass, "/Admin/SchoolGradeClass/Index");
            Add("Tài khoản giáo viên chưa liên kết hồ sơ", teaAccNoProfile, "/Admin/Score/Index");
            Add("Lớp học chưa có học sinh", emptyClass, "/Admin/SchoolGradeClass/Index");
            if (sem == null)
                vm.Alerts.Add(new AlertRow { Text = "Chưa có học kỳ nào trong hệ thống", Count = 1, Link = "#" });

            return View(vm);
        }

        public IActionResult Logout()
        {
            Functions.AdminUserID = 0;
            Functions.AdminUserName = string.Empty;
            Functions.AdminEmail = string.Empty;
            Functions.Message = string.Empty;
            return RedirectToAction("Index", "Login");
        }
    }
}