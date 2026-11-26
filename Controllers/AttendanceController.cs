using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
    public class AttendanceController : Controller
    {
        private readonly DataContext _context;
        public AttendanceController(DataContext context)
        {
            _context = context;
        }

        // Trang điểm danh: giáo viên chỉ thấy và chỉ điểm danh được các lớp mình dạy
        public IActionResult Index(int? classId, DateTime? date)
        {
            if (!Functions.IsTeacherLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var day = (date ?? DateTime.Today).Date;
            var classes = GetClasses();   // chỉ gồm các lớp giáo viên này được phân công

            // Gõ tay classId của lớp không dạy trên thanh địa chỉ -> báo lỗi và quay về lớp của mình
            if (classId.HasValue && !classes.Any(c => c.Id == classId.Value))
            {
                TempData["AttendanceMessage"] = "Bạn không được phân công dạy lớp này nên không thể xem hoặc điểm danh lớp này.";
                TempData["AttendanceError"] = true;
                return RedirectToAction(nameof(Index), new { classId = classes.FirstOrDefault()?.Id, date = day.ToString("yyyy-MM-dd") });
            }

            // Chưa chọn lớp thì mở sẵn lớp đầu tiên của giáo viên
            if (!classId.HasValue && classes.Count > 0)
            {
                classId = classes[0].Id;
            }

            var vm = new AttendanceIndexViewModel
            {
                Classes = classes,
                ClassId = classId,
                Date = day
            };

            if (classId.HasValue)
            {
                var saved = _context.TblAttendances
                    .Where(a => a.ClassId == classId.Value && a.AttendanceDate == day)
                    .ToList();

                vm.AlreadySaved = saved.Any();
                vm.Students = GetStudents(classId.Value)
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(int classId, DateTime date, List<AttendanceItem> items)
        {
            if (!Functions.IsTeacherLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var day = date.Date;

            // Kiểm tra quyền ở phía server: không dạy lớp này thì không được lưu
            if (!GetTeachingClassIds().Contains(classId))
            {
                TempData["AttendanceMessage"] = "Bạn không được phân công dạy lớp này nên không thể điểm danh lớp này.";
                TempData["AttendanceError"] = true;
                return RedirectToAction(nameof(Index), new { date = day.ToString("yyyy-MM-dd") });
            }

            if (day > DateTime.Today)
            {
                TempData["AttendanceMessage"] = "Không thể điểm danh cho ngày chưa tới.";
                TempData["AttendanceError"] = true;
                return RedirectToAction(nameof(Index), new { classId, date = day.ToString("yyyy-MM-dd") });
            }

            var validIds = GetStudents(classId).Select(s => s.Id).ToHashSet();
            var existing = _context.TblAttendances
                .Where(a => a.ClassId == classId && a.AttendanceDate == day)
                .ToList();

            var teacherId = GetCurrentTeacherId();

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
                        TeacherId = teacherId,
                        CreatedAt = now
                    });
                }
                else
                {
                    rec.Status = item.Status;
                    rec.Note = note;
                    rec.TeacherId = teacherId;
                    rec.UpdatedAt = now;
                }
                count++;
            }

            _context.SaveChanges();

            TempData["AttendanceMessage"] = $"Đã lưu điểm danh cho {count} học sinh.";
            return RedirectToAction(nameof(Index), new { classId, date = day.ToString("yyyy-MM-dd") });
        }

        private int? GetCurrentTeacherId()
        {
            var userId = Functions.TeacherUserID;
            return _context.Teachers
            .Where(t => t.TeacherUserID == userId)
                .Select(t => (int?)t.TeacherID)
                .FirstOrDefault();
        }

        // Các lớp giáo viên đang đăng nhập được phân công dạy
        // (Admin phân công qua Thời khóa biểu: ClassID + TeacherUserID, đang hoạt động)
        private List<int> GetTeachingClassIds()
        {
            var userId = Functions.TeacherUserID;
            return _context.Timetables
                .Where(t => t.TeacherUserID == userId && t.IsActive == true)
                .Select(t => t.ClassID)
                .Distinct()
                .ToList();
        }

        private List<AttendanceOption> GetClasses()
        {
            var teachingIds = GetTeachingClassIds();
            return _context.SchoolGradeClasses
                .Where(c => c.IsActive && teachingIds.Contains(c.ID))
                .OrderBy(c => c.GradeName).ThenBy(c => c.ClassName)
                .Select(c => new AttendanceOption
                {
                    Id = c.ID,
                    Name = c.ClassName ?? "",
                    Count = _context.Students.Count(s => s.ClassID == c.ID && s.IsActive)
                })
                .ToList();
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