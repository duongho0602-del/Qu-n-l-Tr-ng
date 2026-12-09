using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
    public class HomeController : Controller
    {
        private readonly DataContext _context;
        public HomeController(DataContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            if (!Functions.IsTeacherLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var sem = DashboardHelper.CurrentSemester(_context);
            var vm = new TeacherDashboardViewModel
            {
                TeacherName = string.IsNullOrEmpty(Functions.TeacherFullName) ? Functions.TeacherUserName : Functions.TeacherFullName,
                TodayText = DashboardHelper.VnDate(DateTime.Now),
                SemesterId = sem?.SemesterID ?? 0,
                SemesterLabel = DashboardHelper.SemesterLabel(sem),
                SubjectCount = _context.Subjects.Count(s => s.IsActive)
            };

            int tuid = Functions.TeacherUserID;

            // Lịch dạy hôm nay + các lớp giáo viên được phân công (theo thời khóa biểu của học kỳ hiện tại)
            // SỬA: truyền học kỳ để không lẫn tiết của học kỳ khác
            vm.Lessons = DashboardHelper.TodayLessons(_context, tuid, null, vm.SemesterId);
            // SỬA: chỉ lấy lớp được phân công trong học kỳ hiện tại
            var assignedIds = DashboardHelper.AssignedClassIds(_context, tuid, vm.SemesterId);
            vm.Scoped = assignedIds.Count > 0;

            List<int>? studentIds = null;
            if (vm.Scoped)
            {
                studentIds = _context.Students
                    .Where(s => s.IsActive && assignedIds.Contains(s.ClassID ?? 0))
                    .Select(s => s.StudentID).ToList();
                vm.ClassCount = assignedIds.Count;
                vm.StudentCount = studentIds.Count;
            }
            else
            {
                vm.ClassCount = _context.SchoolGradeClasses.Count(c => c.IsActive);
                vm.StudentCount = _context.Students.Count(s => s.IsActive);
            }

            // Hồ sơ giáo viên gắn với tài khoản đang đăng nhập (nếu có)
            int? teacherId = _context.Teachers.Where(t => t.TeacherUserID == tuid)
                                .Select(t => (int?)t.TeacherID).FirstOrDefault();
            vm.HasTeacherProfile = teacherId.HasValue;
            if (teacherId.HasValue)
                vm.MyScoreCount = _context.Scores.Count(s => s.TeacherID == teacherId);

            var raws = DashboardHelper.LoadScores(_context, vm.SemesterId, studentIds);
            var subjAvgs = DashboardHelper.SubjectAverages(raws);
            var overall = DashboardHelper.OverallByStudent(subjAvgs);

            vm.SemesterAvg = DashboardHelper.Mean(overall.Values);
            vm.Buckets = DashboardHelper.Buckets(overall.Values);
            vm.StudentsWithScores = overall.Count;
            vm.CompletionPercent = vm.StudentCount == 0 ? 0
                : (int)Math.Round(Math.Min(overall.Count, vm.StudentCount) * 100.0 / vm.StudentCount);

            var names = _context.Subjects.ToDictionary(s => s.SubjectID, s => s.SubjectName ?? "");
            vm.Subjects = DashboardHelper.SubjectStats(subjAvgs, names);
            vm.Classes = DashboardHelper.ClassStats(_context, raws, overall, vm.Scoped ? assignedIds : null);
            vm.Recent = DashboardHelper.Recent(_context, 6, null, vm.MyScoreCount > 0 ? teacherId : null);

            // Chuyên cần hôm nay của các lớp phụ trách + thông báo cho giáo viên
            vm.Attendance = DashboardHelper.AttendanceFor(_context, DateTime.Today, DateTime.Today,
                                                          vm.Scoped ? assignedIds : null);
            vm.Notices = DashboardHelper.Notices(_context, "Teacher", 4);

            return View(vm);
        }

        public ActionResult Logout()
        {
            Functions.TeacherFullName = string.Empty;
            Functions.TeacherUserID = 0;
            Functions.TeacherUserName = string.Empty;
            Functions.TeacherEmail = string.Empty;
            Functions.Message = string.Empty;
            return RedirectToAction("Index", "Login");
        }
    }
}