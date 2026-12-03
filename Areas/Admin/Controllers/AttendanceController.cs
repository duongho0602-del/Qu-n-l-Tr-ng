using aznews.Areas.Admin.Models;
using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AttendanceController : Controller
    {
        private readonly DataContext _context;

        public AttendanceController(DataContext context)
        {
            _context = context;
        }

        // Chưa đăng nhập Admin thì chuyển về trang Login (áp dụng cho mọi action bên dưới)
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!Functions.IsLogin())
            {
                context.Result = RedirectToAction("Index", "Login");
                return;
            }
            base.OnActionExecuting(context);
        }

        // Tổng quan điểm danh toàn trường theo ngày; chọn 1 lớp để xem / sửa chi tiết
        public IActionResult Index(int? classId, DateTime? date)
        {
            var day = (date ?? DateTime.Today).Date;

            var classes = _context.SchoolGradeClasses
                .Where(c => c.IsActive)
                .OrderBy(c => c.GradeName).ThenBy(c => c.ClassName)
                .Select(c => new { c.ID, c.ClassName })
                .ToList();

            var studentCounts = _context.Students
                .Where(s => s.IsActive && s.ClassID != null)
                .GroupBy(s => s.ClassID!.Value)
                .Select(g => new { ClassId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.ClassId, x => x.Count);

            var records = _context.TblAttendances
                .Where(a => a.AttendanceDate == day)
                .ToList();

            var teacherNames = LoadTeacherNames(records);

            var rows = classes.Select(c =>
            {
                var recs = records.Where(r => r.ClassId == c.ID).ToList();
                studentCounts.TryGetValue(c.ID, out var total);

                string? takenBy = null;
                if (recs.Count > 0)
                {
                    var withTeacher = recs.FirstOrDefault(r => r.TeacherId.HasValue);
                    if (withTeacher == null)
                    {
                        takenBy = "Quản trị viên";
                    }
                    else if (!teacherNames.TryGetValue(withTeacher.TeacherId!.Value, out takenBy))
                    {
                        takenBy = "Giáo viên";
                    }
                }

                return new AdminAttendanceClassRow
                {
                    ClassId = c.ID,
                    ClassName = c.ClassName ?? "",
                    Total = total,
                    Present = recs.Count(r => r.Status == AttendanceStatus.Present),
                    Late = recs.Count(r => r.Status == AttendanceStatus.Late),
                    Excused = recs.Count(r => r.Status == AttendanceStatus.ExcusedAbsent),
                    Absent = recs.Count(r => r.Status == AttendanceStatus.UnexcusedAbsent),
                    Recorded = recs.Count,
                    TakenBy = takenBy
                };
            }).ToList();

            var taken = rows.Where(r => r.Taken).ToList();
            var vm = new AdminAttendanceViewModel
            {
                Date = day,
                Classes = rows,
                TotalStudents = rows.Sum(r => r.Total),
                TakenStudents = taken.Sum(r => r.Total),
                Present = taken.Sum(r => r.Present),
                Late = taken.Sum(r => r.Late),
                Excused = taken.Sum(r => r.Excused),
                Absent = taken.Sum(r => r.Absent),
                ClassesTaken = taken.Count
            };

            if (classId.HasValue)
            {
                var cls = classes.FirstOrDefault(c => c.ID == classId.Value);
                if (cls == null)
                {
                    TempData["AttendanceMessage"] = "Không tìm thấy lớp này.";
                    TempData["AttendanceError"] = true;
                    return RedirectToAction(nameof(Index), new { date = day.ToString("yyyy-MM-dd") });
                }

                var saved = records.Where(a => a.ClassId == cls.ID).ToList();
                vm.ClassId = cls.ID;
                vm.ClassName = cls.ClassName ?? "";
                vm.AlreadySaved = saved.Any();
                vm.Students = GetStudents(cls.ID)
                    .Select(s =>
                    {
                        var rec = saved.FirstOrDefault(a => a.StudentId == s.Id);
                        return new AttendanceStudentRow
                        {
                            StudentId = s.Id,
                            Name = s.Name,
                            Code = s.Code,
                            // Chưa điểm danh thì mặc định là có mặt
                            Status = rec?.Status ?? AttendanceStatus.Present,
                            Note = rec?.Note
                        };
                    })
                    .ToList();
            }

            return View(vm);
        }

        // Admin có toàn quyền: lưu / sửa điểm danh của bất kỳ lớp nào
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(int classId, DateTime date, List<AttendanceItem> items)
        {
            var day = date.Date;
            var back = new { classId, date = day.ToString("yyyy-MM-dd") };

            if (day > DateTime.Today)
            {
                TempData["AttendanceMessage"] = "Không thể điểm danh cho ngày chưa tới.";
                TempData["AttendanceError"] = true;
                return RedirectToAction(nameof(Index), back);
            }

            if (!_context.SchoolGradeClasses.Any(c => c.ID == classId && c.IsActive))
            {
                TempData["AttendanceMessage"] = "Không tìm thấy lớp này.";
                TempData["AttendanceError"] = true;
                return RedirectToAction(nameof(Index), new { date = day.ToString("yyyy-MM-dd") });
            }

            var validIds = GetStudents(classId).Select(s => s.Id).ToHashSet();
            var existing = _context.TblAttendances
                .Where(a => a.ClassId == classId && a.AttendanceDate == day)
                .ToList();

            var now = DateTime.Now;
            var count = 0;
            foreach (var item in items ?? new List<AttendanceItem>())
            {
                if (!validIds.Contains(item.StudentId) || !AttendanceStatus.IsValid(item.Status))
                {
                    continue;
                }

                var note = string.IsNullOrWhiteSpace(item.Note) ? null : item.Note.Trim();
                if (note != null && note.Length > 200)
                {
                    note = note.Substring(0, 200);
                }

                var rec = existing.FirstOrDefault(a => a.StudentId == item.StudentId);
                if (rec == null)
                {
                    _context.TblAttendances.Add(new TblAttendance
                    {
                        ClassId = classId,
                        StudentId = item.StudentId,
                        AttendanceDate = day,
                        Status = item.Status,
                        Note = note,
                        TeacherId = null,   // do Admin nhập
                        CreatedAt = now
                    });
                }
                else
                {
                    rec.Status = item.Status;
                    rec.Note = note;
                    rec.UpdatedAt = now;    // giữ nguyên TeacherId của người điểm danh ban đầu
                }
                count++;
            }

            _context.SaveChanges();

            TempData["AttendanceMessage"] = $"Đã lưu điểm danh cho {count} học sinh.";
            return RedirectToAction(nameof(Index), back);
        }

        // Tên giáo viên đã điểm danh; lỗi ở bảng giáo viên không được làm hỏng cả trang
        private Dictionary<int, string> LoadTeacherNames(List<TblAttendance> records)
        {
            var ids = records.Where(r => r.TeacherId.HasValue).Select(r => r.TeacherId!.Value).Distinct().ToList();
            if (ids.Count == 0) return new Dictionary<int, string>();
            try
            {
                return _context.Teachers
                    .Where(t => ids.Contains(t.TeacherID))
                    .Select(t => new { t.TeacherID, t.FullName })
                    .ToList()
                    .ToDictionary(t => t.TeacherID, t => string.IsNullOrWhiteSpace(t.FullName) ? "Giáo viên" : t.FullName!);
            }
            catch (Exception)
            {
                return new Dictionary<int, string>();
            }
        }

        private List<AttendanceOption> GetStudents(int classId)
        {
            return _context.Students
                .Where(s => s.ClassID == classId && s.IsActive)
                .OrderBy(s => s.FullName)
                .Select(s => new AttendanceOption
                {
                    Id = s.StudentID,
                    Name = s.FullName ?? s.StudentCode ?? "",
                    Code = s.StudentCode
                })
                .ToList();
        }
    }
}
