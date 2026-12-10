using aznews.Areas.Admin.Models;
using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using aznews.Services;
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

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!Functions.IsLogin())
            {
                context.Result = RedirectToAction("Index", "Login");
            }
            base.OnActionExecuting(context);
        }

        // Học kỳ đang chọn ở thanh trên (Session), mặc định là học kỳ hiện hành
        private int? CurrentSemId()
        {
            return HttpContext.Session.GetInt32("SemesterID")
                   ?? DashboardHelper.CurrentSemester(_context)?.SemesterID
                   ?? _context.Semesters.OrderByDescending(s => s.SemesterID).Select(s => (int?)s.SemesterID).FirstOrDefault();
        }

        // Năm học của một học kỳ
        private string? YearOf(int? semId)
        {
            if (semId == null) return null;
            return _context.Semesters.Where(s => s.SemesterID == semId)
                                     .Select(s => s.SchoolYear).FirstOrDefault();
        }

        // Các lớp thuộc năm học của học kỳ đang chọn (tránh hiện trùng tên lớp của các năm khác).
        // alwaysIncludeId: luôn giữ lớp này trong danh sách (dùng khi sửa một tiết cũ).
        private List<tblSchoolGradeClass> ClassesOfYear(int? semId, bool activeOnly = false, int? alwaysIncludeId = null)
        {
            var year = YearOf(semId);
            var q = _context.SchoolGradeClasses.AsQueryable();
            if (activeOnly) q = q.Where(c => c.IsActive);
            if (!string.IsNullOrEmpty(year))
                q = q.Where(c => c.SchoolYear == year || c.ID == alwaysIncludeId);
            return q.OrderBy(c => c.GradeName).ThenBy(c => c.ClassName).ToList();
        }

        private void LoadDropdowns(tblTimetable? model = null)
        {
            // Dữ liệu cho form thêm tay (chỉ tính các tiết của học kỳ đang chọn)
            int? semId = model?.SemesterID ?? CurrentSemId();

            ViewBag.Classes = new SelectList(
                ClassesOfYear(semId, alwaysIncludeId: model?.ClassID), "ID", "ClassName", model?.ClassID);

            ViewBag.Teachers = new SelectList(
                _context.TeacherUsers.ToList(), "TeacherUserID", "TeacherUserName", model?.TeacherUserID);

            ViewBag.Days = new SelectList(
                new[] {
                    new { Value = 2, Text = "Thứ 2" }, new { Value = 3, Text = "Thứ 3" },
                    new { Value = 4, Text = "Thứ 4" }, new { Value = 5, Text = "Thứ 5" },
                    new { Value = 6, Text = "Thứ 6" }, new { Value = 7, Text = "Thứ 7" }
                }, "Value", "Text", model?.DayOfWeek);

            ViewBag.Periods = new SelectList(
                Enumerable.Range(1, 10).Select(i => new { Value = i, Text = "Tiết " + i }),
                "Value", "Text", model?.Period);

            var clsNames = _context.SchoolGradeClasses.ToDictionary(c => c.ID, c => c.ClassName ?? "");
            var slots = _context.Timetables
                .Where(t => t.IsActive != false && (semId == null || t.SemesterID == semId)).ToList()
                .Select(t => new
                {
                    c = t.ClassID, t = t.TeacherUserID, d = t.DayOfWeek, p = t.Period,
                    s = t.SubjectName, cn = clsNames.GetValueOrDefault(t.ClassID, "")
                }).ToList();

            var profiles = _context.Teachers.ToList()
                .Where(t => t.TeacherUserID != null)
                .GroupBy(t => t.TeacherUserID!.Value)
                .ToDictionary(g => g.Key, g => g.First());
            var teacherList = _context.TeacherUsers.ToList().Select(u => new
            {
                id = u.TeacherUserID,
                name = profiles.TryGetValue(u.TeacherUserID, out var pr) && !string.IsNullOrEmpty(pr.FullName)
                        ? pr.FullName : u.TeacherUserName,
                spec = profiles.TryGetValue(u.TeacherUserID, out var pr2) ? pr2.Specialization ?? "" : ""
            }).ToList();

            var subjectList = _context.Subjects.Where(s => s.IsActive)
                .OrderBy(s => s.SubjectName).Select(s => s.SubjectName).ToList();

            ViewBag.TTData = JsonSerializer.Serialize(new { slots, teachers = teacherList, subjects = subjectList });
        }

        // READ: danh sách, lọc theo lớp và học kỳ đang chọn
        public IActionResult Index(int? classId)
        {
            int? semId = CurrentSemId();
            var query = _context.Timetables.AsQueryable();
            if (semId != null) query = query.Where(t => t.SemesterID == semId);
            if (classId != null && classId > 0)
                query = query.Where(t => t.ClassID == classId);

            var list = query.OrderBy(t => t.ClassID).ThenBy(t => t.DayOfWeek).ThenBy(t => t.Period).ToList();

            ViewBag.Classes = new SelectList(ClassesOfYear(semId), "ID", "ClassName", classId);
            ViewBag.ClassDict = _context.SchoolGradeClasses.ToDictionary(c => c.ID, c => c.ClassName ?? "");
            ViewBag.TeacherDict = _context.TeacherUsers.ToDictionary(t => t.TeacherUserID, t => t.TeacherUserName ?? "");
            return View(list);
        }

        // XEM TRƯỚC: theo lớp hoặc theo giáo viên, trong học kỳ đang chọn
        public IActionResult Preview(int? classId, string? teacher)
        {
            int? semId = CurrentSemId();

            // Chỉ các lớp đang hoạt động thuộc năm học của học kỳ đang chọn
            var classes = ClassesOfYear(semId, activeOnly: true);

            // Tên lớp lấy từ tất cả lớp để ô trong bảng của giáo viên luôn hiện đúng tên
            var clsNames = _context.SchoolGradeClasses.ToDictionary(c => c.ID, c => c.ClassName ?? "");

            var profiles = _context.Teachers.ToList()
                .Where(t => t.TeacherUserID != null)
                .GroupBy(t => t.TeacherUserID!.Value)
                .ToDictionary(g => g.Key, g => g.First());
            var userNames = _context.TeacherUsers.ToDictionary(u => u.TeacherUserID, u => u.TeacherUserName ?? "");
            ViewBag.TeacherNames = userNames.ToDictionary(
                kv => kv.Key,
                kv => profiles.TryGetValue(kv.Key, out var p) && !string.IsNullOrEmpty(p.FullName) ? p.FullName! : kv.Value);

            ViewBag.TeacherOptions = profiles.Values
                .OrderBy(t => t.TeacherCode)
                .Select(t => $"{t.TeacherCode} - {t.FullName}").ToList();
            ViewBag.TeacherQuery = teacher ?? "";
            ViewBag.ClassNames = clsNames;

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
                var tl = _context.Timetables
                    .Where(t => t.TeacherUserID == found.TeacherUserID && t.IsActive == true
                             && (semId == null || t.SemesterID == semId))
                    .ToList();
                return View(tl);
            }

            // Lớp được chọn không thuộc năm học đang xem (ví dụ link cũ) thì lấy lớp đầu tiên
            if (classId == null || !classes.Any(c => c.ID == classId))
                classId = classes.FirstOrDefault()?.ID;
            ViewBag.Mode = "class";
            ViewBag.Classes = new SelectList(classes, "ID", "ClassName", classId);
            ViewBag.Title = "lớp " + (classes.FirstOrDefault(c => c.ID == classId)?.ClassName ?? "");

            var list = _context.Timetables
                .Where(t => t.ClassID == classId && t.IsActive == true
                         && (semId == null || t.SemesterID == semId))
                .ToList();
            return View(list);
        }

        // ===== TẠO THỜI KHÓA BIỂU TỰ ĐỘNG =====
        [HttpGet]
        public IActionResult AutoGenerate()
        {
            var dbYears = _context.SchoolGradeClasses
                .Where(c => !string.IsNullOrEmpty(c.SchoolYear))
                .Select(c => c.SchoolYear!)
                .Distinct()
                .ToList();

            var defaultYears = new List<string> { "2026-2027", "2025-2026" };
            var years = dbYears.Concat(defaultYears)
                .Where(y => !string.IsNullOrWhiteSpace(y))
                .Distinct()
                .OrderByDescending(y => y)
                .ToList();

            var curSemId = CurrentSemId();
            var allSems = _context.Semesters.ToList();
            var curSem = allSems.FirstOrDefault(s => s.SemesterID == curSemId) ?? allSems.FirstOrDefault();

            var curYear = curSem?.SchoolYear
                          ?? dbYears.FirstOrDefault()
                          ?? years.FirstOrDefault();

            ViewBag.Years = new SelectList(years, curYear);

            var yearSems = string.IsNullOrEmpty(curYear)
                ? allSems
                : allSems.Where(s => s.SchoolYear == curYear).ToList();

            var hk1 = yearSems.FirstOrDefault(s => (s.SemesterName ?? "").Contains("1"))
                      ?? allSems.FirstOrDefault(s => (s.SemesterName ?? "").Contains("1"))
                      ?? allSems.FirstOrDefault();

            var hk2 = yearSems.FirstOrDefault(s => (s.SemesterName ?? "").Contains("2"))
                      ?? allSems.FirstOrDefault(s => (s.SemesterName ?? "").Contains("2"))
                      ?? allSems.FirstOrDefault(s => hk1 != null && s.SemesterID != hk1.SemesterID);

            var terms = new List<object>();
            if (hk1 != null) terms.Add(new { SemesterID = hk1.SemesterID, Text = "Học kỳ 1" });
            if (hk2 != null && hk2.SemesterID != hk1?.SemesterID)
                terms.Add(new { SemesterID = hk2.SemesterID, Text = "Học kỳ 2" });

            if (terms.Count == 1 && hk1 != null)
                terms.Add(new { SemesterID = hk1.SemesterID, Text = "Học kỳ 2" });

            int? selectedSemId = terms.Cast<dynamic>().Any(t => (int)t.SemesterID == curSem?.SemesterID)
                ? curSem?.SemesterID
                : hk1?.SemesterID;

            ViewBag.Semesters = new SelectList(terms, "SemesterID", "Text", selectedSemId);
            return View();
        }

        [HttpPost]
        public IActionResult AutoGenerate(int? semesterId, string? schoolYear, int periodsPerDay = 10, bool clearOld = true)
        {
            semesterId ??= CurrentSemId();
            if (semesterId == null)
            {
                TempData["Error"] = "Không xác định được học kỳ để tạo thời khóa biểu.";
                return RedirectToAction(nameof(AutoGenerate));
            }

            var classIds = _context.SchoolGradeClasses
                .Where(c => c.IsActive && (string.IsNullOrEmpty(schoolYear) || c.SchoolYear == schoolYear))
                .Select(c => c.ID).ToList();

            if (classIds.Count == 0)
            {
                TempData["Error"] = "Không có lớp nào để xếp.";
                return RedirectToAction(nameof(AutoGenerate));
            }

            var res = TimetableGenerator.Generate(_context, classIds,
                new TimetableOptions { PeriodsPerDay = periodsPerDay }, semesterId);

            if (res.Items.Count == 0)
            {
                TempData["Error"] = "Không xếp được tiết nào. " + string.Join(" | ", res.Problems.Take(5));
                return RedirectToAction(nameof(AutoGenerate));
            }

            foreach (var item in res.Items)
            {
                item.SemesterID = semesterId;
            }

            using var tx = _context.Database.BeginTransaction();
            if (clearOld)
            {
                var old = _context.Timetables
                    .Where(t => classIds.Contains(t.ClassID) && t.SemesterID == semesterId).ToList();
                _context.Timetables.RemoveRange(old);
            }
            _context.Timetables.AddRange(res.Items);
            _context.SaveChanges();
            tx.Commit();

            HttpContext.Session.SetInt32("SemesterID", semesterId.Value);

            TempData["Success"] = $"Đã xếp {res.Items.Count} tiết cho {classIds.Count} lớp.";
            if (res.Problems.Count > 0)
                TempData["Warning"] = string.Join(" | ", res.Problems.Take(6));
            return RedirectToAction(nameof(Index));
        }

        // CREATE (GET)
        public IActionResult Create()
        {
            LoadDropdowns();
            return View(new tblTimetable { IsActive = true, SemesterID = CurrentSemId() });
        }

        // CREATE (POST)
        [HttpPost]
        public IActionResult Create(tblTimetable model, int[] periods)
        {
            ModelState.Remove("Period");
            model.SemesterID ??= CurrentSemId();

            if (periods == null || periods.Length == 0)
                ModelState.AddModelError("", "Vui lòng chọn ít nhất một tiết!");

            if (periods != null)
            {
                foreach (var p in periods)
                {
                    if (_context.Timetables.Any(t => t.SemesterID == model.SemesterID && t.ClassID == model.ClassID
                        && t.DayOfWeek == model.DayOfWeek && t.Period == p))
                        ModelState.AddModelError("", $"Lớp này đã có môn ở tiết {p}!");

                    if (_context.Timetables.Any(t => t.SemesterID == model.SemesterID && t.TeacherUserID == model.TeacherUserID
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
                        IsActive = model.IsActive,
                        SemesterID = model.SemesterID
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
        public IActionResult Edit(tblTimetable model)
        {
            if (model.SemesterID == null)
                model.SemesterID = _context.Timetables.AsNoTracking()
                    .Where(t => t.ID == model.ID).Select(t => t.SemesterID).FirstOrDefault();

            if (_context.Timetables.Any(t => t.ID != model.ID && t.SemesterID == model.SemesterID && t.ClassID == model.ClassID
                && t.DayOfWeek == model.DayOfWeek && t.Period == model.Period))
                ModelState.AddModelError("", "Lớp này đã có môn ở tiết đó!");

            if (_context.Timetables.Any(t => t.ID != model.ID && t.SemesterID == model.SemesterID && t.TeacherUserID == model.TeacherUserID
                && t.DayOfWeek == model.DayOfWeek && t.Period == model.Period))
                ModelState.AddModelError("", "Giáo viên này đã có lịch dạy ở tiết đó!");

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

            var model = _context.Timetables.Find(id);
            if (model == null) return NotFound();

            ViewBag.ClassName = _context.SchoolGradeClasses.Find(model.ClassID)?.ClassName;
            ViewBag.TeacherName = _context.TeacherUsers.Find(model.TeacherUserID)?.TeacherUserName;
            return View(model);
        }

        // DELETE (POST)
        [HttpPost, ActionName("Delete")]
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