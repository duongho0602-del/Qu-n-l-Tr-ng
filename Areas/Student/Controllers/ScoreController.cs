using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Student.Controllers
{
    [Area("Student")]
    public class ScoreController : Controller
    {
        private readonly DataContext _context;

        public ScoreController(DataContext context)
        {
            _context = context;
        }

        // Học sinh chỉ xem điểm của CHÍNH MÌNH (chỉ đọc, không sửa)
        public IActionResult Index(int? semesterId)
        {
            if (!Functions.IsStudentLogin())
                return RedirectToAction("Index", "Login");

            int uid = Functions.StudentUserID;

            // Danh sách học kỳ; mặc định chọn học kỳ hiện tại
            var semesters = _context.Semesters
                .OrderByDescending(s => s.SchoolYear).ThenBy(s => s.SemesterName)
                .ToList();
            if (!semesterId.HasValue || semesterId == 0)
                semesterId = semesters.FirstOrDefault(s => s.IsCurrent)?.SemesterID
                             ?? semesters.FirstOrDefault()?.SemesterID ?? 0;

            ViewBag.SemesterList = semesters.Select(s => new SelectListItem
            {
                Text = s.SchoolYear + " - " + s.SemesterName,
                Value = s.SemesterID.ToString(),
                Selected = s.SemesterID == semesterId
            }).ToList();

            var vm = new StudentScoreViewModel { SemesterId = semesterId ?? 0 };

            // Tìm hồ sơ học sinh gắn với tài khoản đang đăng nhập
            var student = _context.Students
                .Include(s => s.SchoolGradeClass)
                .FirstOrDefault(s => s.StudentUserID == uid);
            if (student == null)
                return View(vm);   // HasProfile = false -> view báo chưa liên kết hồ sơ

            vm.HasProfile = true;
            vm.StudentCode = student.StudentCode;
            vm.FullName = student.FullName;
            vm.ClassName = student.SchoolGradeClass?.ClassName;
            vm.Types = _context.ScoreTypes.OrderBy(t => t.ScoreTypeID).ToList();

            var scores = _context.Scores
                .Include(s => s.Subject)
                .Include(s => s.ScoreType)
                .Where(s => s.StudentID == student.StudentID && s.SemesterID == semesterId)
                .OrderBy(s => s.ScoreID)
                .ToList();

            // Gom theo môn; TB môn = SUM(điểm x hệ số) / SUM(hệ số)
            foreach (var g in scores.GroupBy(s => s.SubjectID).OrderBy(g => g.First().Subject?.SubjectName))
            {
                var row = new StudentScoreSubjectRow { SubjectName = g.First().Subject?.SubjectName };
                foreach (var sc in g)
                {
                    if (!row.ByType.ContainsKey(sc.ScoreTypeID))
                        row.ByType[sc.ScoreTypeID] = new List<decimal>();
                    row.ByType[sc.ScoreTypeID].Add(sc.ScoreValue);
                }
                decimal weight = g.Sum(x => (decimal)(x.ScoreType?.Coefficient ?? 1));
                if (weight > 0)
                    row.Avg = Math.Round(g.Sum(x => x.ScoreValue * (x.ScoreType?.Coefficient ?? 1)) / weight, 2);
                vm.Rows.Add(row);
            }

            var avgs = vm.Rows.Where(r => r.Avg.HasValue).Select(r => r.Avg!.Value).ToList();
            if (avgs.Count > 0)
                vm.Overall = Math.Round(avgs.Average(), 2);

            return View(vm);
        }
    }
}
