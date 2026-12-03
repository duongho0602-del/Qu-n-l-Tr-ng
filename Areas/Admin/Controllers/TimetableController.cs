using aznews.Areas.Admin.Models;
using aznews.Models;
using aznews.Services;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class TimetableController : Controller
    {
        private readonly DataContext _context;

        public TimetableController(DataContext context)
        {
            _context = context;
        }

        // Kiểm tra đăng nhập Admin cho tất cả action
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!Functions.IsLogin())
            {
                context.Result = RedirectToAction("Index", "Login");
                return;
            }
            base.OnActionExecuting(context);
        }

        // Đổ dữ liệu cho các dropdown
        private void LoadDropdowns(tblTimetable? model = null)
        {
            var classes = _context.SchoolGradeClasses.AsNoTracking().ToList();
            ViewBag.Classes = new SelectList(classes, "ID", "ClassName", model?.ClassID);

            var teacherUsers = _context.TeacherUsers.AsNoTracking().ToList();
            ViewBag.Teachers = new SelectList(teacherUsers, "TeacherUserID", "TeacherUserName", model?.TeacherUserID);

            ViewBag.Days = new SelectList(
                new[] {
                    new { Value = 2, Text = "Thứ 2" }, new { Value = 3, Text = "Thứ 3" },
                    new { Value = 4, Text = "Thứ 4" }, new { Value = 5, Text = "Thứ 5" },
                    new { Value = 6, Text = "Thứ 6" }, new { Value = 7, Text = "Thứ 7" }
                }, "Value", "Text", model?.DayOfWeek);

            ViewBag.Periods = new SelectList(
                Enumerable.Range(1, 10).Select(i => new { Value = i, Text = "Tiết " + i }),
                "Value", "Text", model?.Period);

            // Dữ liệu cho form thêm tay (JS dùng để khóa tiết bận và lọc giáo viên theo môn)
            var clsNames = classes.ToDictionary(c => c.ID, c => c.ClassName ?? "");
            var slots = _context.Timetables.AsNoTracking()
                .Where(t => t.IsActive != false)
                .Select(t => new
                {
                    c = t.ClassID,
                    t = t.TeacherUserID,
                    d = t.DayOfWeek,
                    p = t.Period,
                    s = t.SubjectName,
                    cn = clsNames.GetValueOrDefault(t.ClassID, "")
                }).ToList();

            var profiles = _context.Teachers.AsNoTracking()
                .Where(t => t.TeacherUserID != null)
                .GroupBy(t => t.TeacherUserID!.Value)
                .ToDictionary(g => g.Key, g => g.First());

            var teacherList = teacherUsers.Select(u => new
            {
                id = u.TeacherUserID,
                name = profiles.TryGetValue(u.TeacherUserID, out var pr) && !string.IsNullOrEmpty(pr.FullName)
                        ? pr.FullName : u.TeacherUserName,
                spec = profiles.TryGetValue(u.TeacherUserID, out var pr2) ? pr2.Specialization ?? "" : ""
            }).ToList();

            var subjectList = _context.Subjects.AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.SubjectName)
                .Select(s => s.SubjectName)
                .ToList();

            ViewBag.TTData = JsonSerializer.Serialize(new { slots, teachers = teacherList, subjects = subjectList });
        }

        // READ: danh sách, có lọc theo lớp
        public IActionResult Index(int? classId)
        {
            var query = _context.Timetables.AsNoTracking().AsQueryable();
            if (classId != null && classId > 0)
                query = query.Where(t => t.ClassID == classId);

            var list = query.OrderBy(t => t.ClassID).ThenBy(t => t.DayOfWeek).ThenBy(t => t.Period).ToList();

            var classes = _context.SchoolGradeClasses.AsNoTracking().ToList();
            ViewBag.Classes = new SelectList(classes, "ID", "ClassName", classId);
            ViewBag.ClassDict = classes.ToDictionary(c => c.ID, c => c.ClassName ?? "");
            ViewBag.TeacherDict = _context.TeacherUsers.AsNoTracking()
                .ToDictionary(t => t.TeacherUserID, t => t.TeacherUserName ?? "");
            return View(list);
        }

        // XEM TRƯỚC: theo lớp, hoặc theo giáo viên (gõ tên / mã)
        public IActionResult Preview(int? classId, string? teacher)
        {
            var classes = _context.SchoolGradeClasses.AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.GradeName).ThenBy(c => c.ClassName)
                .ToList();
            var clsNames = classes.ToDictionary(c => c.ID, c => c.ClassName ?? "");

            // Tên thật của giáo viên (nếu chưa có hồ sơ thì dùng tên đăng nhập)
            var profiles = _context.Teachers.AsNoTracking()
                .Where(t => t.TeacherUserID != null)
                .GroupBy(t => t.TeacherUserID!.Value)
                .ToDictionary(g => g.Key, g => g.First());
            var userNames = _context.TeacherUsers.AsNoTracking()
                .ToDictionary(u => u.TeacherUserID, u => u.TeacherUserName ?? "");
            ViewBag.TeacherNames = userNames.ToDictionary(
                kv => kv.Key,
                kv => profiles.TryGetValue(kv.Key, out var p) && !string.IsNullOrEmpty(p.FullName) ? p.FullName! : kv.Value);

            // Gợi ý cho ô nhập: "GV004 - Trần Mai Hoa"
            ViewBag.TeacherOptions = profiles.Values
                .OrderBy(t => t.TeacherCode)
                .Select(t => $"{t.TeacherCode} - {t.FullName}").ToList();
            ViewBag.TeacherQuery = teacher ?? "";
            ViewBag.ClassNames = clsNames;

            // ----- Chế độ theo giáo viên -----
            if (!string.IsNullOrWhiteSpace(teacher))
            {
                var key = teacher.Trim();
                var code = key.Contains(" - ") ? key.Split(" - ")[0].Trim() : key;
                var nkey = TimetableGenerator.Norm(key);

                var found = profiles.Values.FirstOrDefault(t =>
                                string.Equals(t.TeacherCode, code, StringComparison.OrdinalIgnoreCase))
                            ?? profiles.Values.FirstOrDefault(t =>
                                TimetableGenerator.Norm(t.FullName).Contains(nkey)
                                || TimetableGenerator.Norm(t.TeacherCode).Contains(nkey));

                ViewBag.Mode = "teacher";
                ViewBag.Classes = new SelectList(classes, "ID", "ClassName");
                if (found == null)
                {
                    ViewBag.Title = "";
                    ViewBag.NotFound = true;
                    return View(new List<tblTimetable>());
                }

                ViewBag.Title = $"{found.FullName} ({found.TeacherCode})";
                var tl = _context.Timetables.AsNoTracking()
                    .Where(t => t.TeacherUserID == found.TeacherUserID && t.IsActive == true)
                    .OrderBy(t => t.DayOfWeek).ThenBy(t => t.Period)
                    .ToList();
                return View(tl);
            }

            // ----- Chế độ theo lớp -----
            classId ??= classes.FirstOrDefault()?.ID;
            ViewBag.Mode = "class";
            ViewBag.Classes = new SelectList(classes, "ID", "ClassName", classId);
            ViewBag.Title = "lớp " + (classes.FirstOrDefault(c => c.ID == classId)?.ClassName ?? "");

            var list = _context.Timetables.AsNoTracking()
                .Where(t => t.ClassID == classId && t.IsActive == true)
                .OrderBy(t => t.DayOfWeek).ThenBy(t => t.Period)
                .ToList();
            return View(list);
        }

        // ===== TẠO THỜI KHÓA BIỂU TỰ ĐỘNG =====
        [HttpGet]
        public IActionResult AutoGenerate()
        {
            var years = _context.SchoolGradeClasses.AsNoTracking()
                .Where(c => c.SchoolYear != null).Select(c => c.SchoolYear!)
                .Distinct().OrderByDescending(y => y).ToList();
            ViewBag.Years = new SelectList(years);

            // Danh sách học kỳ: nếu DbSet của bạn tên khác "Semesters" thì sửa dòng dưới
            var semesters = _context.Semesters.AsNoTracking()
                .ToList()
                .Select(s => new { s.SemesterID, Text = DashboardHelper.SemesterLabel(s) })
                .ToList();
            ViewBag.Semesters = new SelectList(semesters, "SemesterID", "Text");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AutoGenerate(int? semesterId, string? schoolYear, int periodsPerDay = 10, bool clearOld = true)
        {
            var classIds = _context.SchoolGradeClasses.AsNoTracking()
                .Where(c => c.IsActive && (string.IsNullOrEmpty(schoolYear) || c.SchoolYear == schoolYear))
                .Select(c => c.ID).ToList();

            if (classIds.Count == 0)
            {
                TempData["Error"] = "Không có lớp nào để xếp.";
                return RedirectToAction(nameof(AutoGenerate));
            }

            var res = TimetableGenerator.Generate(_context, classIds,
                new TimetableOptions { PeriodsPerDay = periodsPerDay });

            if (res.Items.Count == 0)
            {
                TempData["Error"] = "Không xếp được tiết nào. " + string.Join(" | ", res.Problems.Take(5));
                return RedirectToAction(nameof(AutoGenerate));
            }

            using var tx = _context.Database.BeginTransaction();
            try
            {
                if (clearOld)
                {
                    var old = _context.Timetables.Where(t => classIds.Contains(t.ClassID)).ToList();
                    _context.Timetables.RemoveRange(old);
                }
                _context.Timetables.AddRange(res.Items);
                _context.SaveChanges();
                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                TempData["Error"] = "Có lỗi xảy ra khi lưu thời khóa biểu tự động.";
                return RedirectToAction(nameof(AutoGenerate));
            }

            TempData["Success"] = $"Đã xếp {res.Items.Count} tiết cho {classIds.Count} lớp.";
            if (res.Problems.Count > 0)
                TempData["Warning"] = string.Join(" | ", res.Problems.Take(6));
            return RedirectToAction(nameof(Index));
        }

        // CREATE (GET)
        public IActionResult Create()
        {
            LoadDropdowns();
            return View(new tblTimetable { IsActive = true });
        }

        // CREATE (POST): nhận nhiều tiết cùng lúc
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(tblTimetable model, int[] periods)
        {
            // Bỏ kiểm tra Period đơn lẻ, vì ta dùng danh sách tiết
            ModelState.Remove("Period");

            if (periods == null || periods.Length == 0)
                ModelState.AddModelError("", "Vui lòng chọn ít nhất một tiết!");

            if (periods != null)
            {
                foreach (var p in periods)
                {
                    if (_context.Timetables.Any(t => t.IsActive != false && t.ClassID == model.ClassID
                        && t.DayOfWeek == model.DayOfWeek && t.Period == p))
                        ModelState.AddModelError("", $"Lớp này đã có môn ở tiết {p}!");

                    if (_context.Timetables.Any(t => t.IsActive != false && t.TeacherUserID == model.TeacherUserID
                        && t.DayOfWeek == model.DayOfWeek && t.Period == p))
                        ModelState.AddModelError("", $"Giáo viên này đã có lịch dạy ở tiết {p}!");
                }
            }

            if (ModelState.IsValid)
            {
                foreach (var p in periods!.Distinct().OrderBy(x => x))
                {
                    _context.Timetables.Add(new tblTimetable
                    {
                        ClassID = model.ClassID,
                        TeacherUserID = model.TeacherUserID,
                        DayOfWeek = model.DayOfWeek,
                        Period = p,
                        SubjectName = model.SubjectName,
                        Room = model.Room,
                        Note = model.Note,
                        IsActive = model.IsActive
                    });
                }
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            LoadDropdowns(model);
            return View(model);
        }

        // EDIT (GET)
        public IActionResult Edit(int? id)
        {
            if (id == null || id == 0) return NotFound();

            var model = _context.Timetables.Find(id);
            if (model == null) return NotFound();

            LoadDropdowns(model);
            return View(model);
        }

        // EDIT (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(tblTimetable model)
        {
            // Kiểm tra trùng, bỏ qua chính bản ghi đang sửa
            if (model.IsActive != false)
            {
                if (_context.Timetables.Any(t => t.ID != model.ID && t.IsActive != false && t.ClassID == model.ClassID
                    && t.DayOfWeek == model.DayOfWeek && t.Period == model.Period))
                    ModelState.AddModelError("", "Lớp này đã có môn ở tiết đó!");

                if (_context.Timetables.Any(t => t.ID != model.ID && t.IsActive != false && t.TeacherUserID == model.TeacherUserID
                    && t.DayOfWeek == model.DayOfWeek && t.Period == model.Period))
                    ModelState.AddModelError("", "Giáo viên này đã có lịch dạy ở tiết đó!");
            }

            if (ModelState.IsValid)
            {
                _context.Timetables.Update(model);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            LoadDropdowns(model);
            return View(model);
        }

        // DELETE (GET)
        public IActionResult Delete(int? id)
        {
            if (id == null || id == 0) return NotFound();

            var model = _context.Timetables.AsNoTracking().FirstOrDefault(t => t.ID == id);
            if (model == null) return NotFound();

            ViewBag.ClassName = _context.SchoolGradeClasses.AsNoTracking()
                .Where(c => c.ID == model.ClassID).Select(c => c.ClassName).FirstOrDefault();
            ViewBag.TeacherName = _context.TeacherUsers.AsNoTracking()
                .Where(t => t.TeacherUserID == model.TeacherUserID).Select(t => t.TeacherUserName).FirstOrDefault();
            return View(model);
        }

        // DELETE (POST)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var model = _context.Timetables.Find(id);
            if (model == null) return NotFound();

            _context.Timetables.Remove(model);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}