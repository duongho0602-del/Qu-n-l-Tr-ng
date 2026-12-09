using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Student.Controllers
{
    [Area("Student")]
    public class HomeController : Controller
    {
        private readonly DataContext _context;
        public HomeController(DataContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            if (!Functions.IsStudentLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var sem = DashboardHelper.CurrentSemester(_context);
            int uid = Functions.StudentUserID;
            var vm = new StudentDashboardViewModel
            {
                AccountName = Functions.StudentUserName,
                TodayText = DashboardHelper.VnDate(DateTime.Now),
                SemesterId = sem?.SemesterID ?? 0,
                SemesterLabel = DashboardHelper.SemesterLabel(sem),
                SchoolYear = sem?.SchoolYear ?? "",
                Initials = DashboardHelper.Initials(Functions.StudentUserName, "HS")
            };

            var student = _context.Students.Include(s => s.SchoolGradeClass)
                .FirstOrDefault(s => s.StudentUserID == uid);

            // Lớp: ưu tiên hồ sơ học sinh, nếu chưa có thì lấy ClassID trên tài khoản (giống trang Thời khóa biểu)
            int? classId = student?.ClassID
                ?? _context.StudentUsers.Where(u => u.StudentUserID == uid).Select(u => u.ClassID).FirstOrDefault();
            vm.ClassId = classId;

            // Phần dùng được kể cả khi chưa có hồ sơ: lịch học hôm nay + thông báo
            if (classId.HasValue)
            {
                // SỬA: truyền học kỳ hiện tại để không lẫn tiết của học kỳ khác
                vm.Lessons = DashboardHelper.TodayLessons(_context, null, classId, vm.SemesterId);
                if (student == null)
                    vm.ClassName = _context.SchoolGradeClasses.Where(c => c.ID == classId)
                                    .Select(c => c.ClassName).FirstOrDefault() ?? "";
            }
            vm.Notices = DashboardHelper.Notices(_context, "Student", 4);

            if (student == null)
                return View(vm);   // HasProfile = false -> view báo chưa liên kết hồ sơ

            vm.HasProfile = true;
            vm.StudentCode = student.StudentCode ?? "";
            vm.FullName = student.FullName ?? "";
            vm.ClassName = student.SchoolGradeClass?.ClassName ?? "";
            vm.Initials = DashboardHelper.Initials(student.FullName, "HS");

            // Chuyên cần tháng này của riêng học sinh
            var first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            vm.Attendance = DashboardHelper.AttendanceFor(_context, first, DateTime.Today, null, student.StudentID);

            // Điểm của cả lớp (để tính xếp hạng và TB lớp theo môn)
            var classmateIds = student.ClassID.HasValue
                ? _context.Students.Where(s => s.IsActive && s.ClassID == student.ClassID)
                                   .Select(s => s.StudentID).ToList()
                : new List<int>();
            if (!classmateIds.Contains(student.StudentID)) classmateIds.Add(student.StudentID);

            var raws = DashboardHelper.LoadScores(_context, vm.SemesterId, classmateIds);
            var subjAvgs = DashboardHelper.SubjectAverages(raws);
            var overall = DashboardHelper.OverallByStudent(subjAvgs);

            var mine = subjAvgs.Where(x => x.StudentID == student.StudentID).ToList();
            vm.ScoreCount = raws.Count(r => r.StudentID == student.StudentID);
            vm.SubjectCount = mine.Count;

            if (overall.TryGetValue(student.StudentID, out var myAvg))
            {
                vm.SemesterAvg = myAvg;
                vm.ClassSize = overall.Count;
                vm.RankInClass = 1 + overall.Count(kv => kv.Value > myAvg);
            }

            // Bảng kết quả từng môn: điểm của em, TB lớp
            var names = _context.Subjects.ToDictionary(s => s.SubjectID, s => s.SubjectName ?? "");
            foreach (var m in mine.OrderBy(x => names.TryGetValue(x.SubjectID, out var n) ? n : ""))
            {
                var classAvg = DashboardHelper.Mean(subjAvgs.Where(x => x.SubjectID == m.SubjectID).Select(x => x.Avg));
                vm.Subjects.Add(new SubjectStatRow
                {
                    Name = names.TryGetValue(m.SubjectID, out var nm) ? nm : "Môn #" + m.SubjectID,
                    Avg = m.Avg,
                    ClassAvg = classAvg,
                    StudentCount = 1
                });
            }
            if (vm.Subjects.Count > 0)
            {
                vm.BestSubject = vm.Subjects.OrderByDescending(s => s.Avg).First().Name;
                vm.WeakestSubject = vm.Subjects.OrderBy(s => s.Avg).First().Name;
            }

            vm.Recent = DashboardHelper.Recent(_context, 5, student.StudentID);
            return View(vm);
        }

        public IActionResult Logout()
        {
            Functions.StudentUserID = 0;
            Functions.StudentUserName = string.Empty;
            Functions.StudentEmail = string.Empty;
            Functions.Message = string.Empty;
            return RedirectToAction("Index", "Login");
        }
    }
}