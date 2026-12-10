using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ScoreController : Controller
    {
        private readonly DataContext _context;

        public ScoreController(DataContext context)
        {
            _context = context;
        }

        // ===== Các danh sách cho ô chọn =====
        private List<SelectListItem> StudentItems(int? currentId = null)
        {
            var students = _context.Students
                .Include(s => s.SchoolGradeClass)
                .Where(s => s.IsActive || s.StudentID == currentId)
                .OrderBy(s => s.SchoolGradeClass!.ClassName).ThenBy(s => s.FullName)
                .ToList();

            var list = students.Select(s => new SelectListItem
            {
                Text = s.StudentCode + " - " + s.FullName +
                       (s.SchoolGradeClass != null ? " (" + s.SchoolGradeClass.ClassName + ")" : ""),
                Value = s.StudentID.ToString()
            }).ToList();
            list.Insert(0, new SelectListItem { Text = "--- Chọn học sinh ---", Value = "0" });
            return list;
        }

        private List<SelectListItem> SubjectItems(int? currentId = null)
        {
            var list = _context.Subjects
                .Where(s => s.IsActive || s.SubjectID == currentId)
                .OrderBy(s => s.SubjectName)
                .Select(s => new SelectListItem { Text = s.SubjectName, Value = s.SubjectID.ToString() })
                .ToList();
            list.Insert(0, new SelectListItem { Text = "--- Chọn môn học ---", Value = "0" });
            return list;
        }

        private List<SelectListItem> SemesterItems(string firstText)
        {
            var list = _context.Semesters
                .OrderByDescending(s => s.SchoolYear).ThenBy(s => s.SemesterName)
                .Select(s => new SelectListItem { Text = s.SchoolYear + " - " + s.SemesterName, Value = s.SemesterID.ToString() })
                .ToList();
            list.Insert(0, new SelectListItem { Text = firstText, Value = "0" });
            return list;
        }

        private List<SelectListItem> ScoreTypeItems(string firstText)
        {
            var list = _context.ScoreTypes
                .OrderBy(t => t.ScoreTypeID)
                .Select(t => new SelectListItem { Text = t.TypeName + " (hệ số " + t.Coefficient + ")", Value = t.ScoreTypeID.ToString() })
                .ToList();
            list.Insert(0, new SelectListItem { Text = firstText, Value = "0" });
            return list;
        }

        private List<SelectListItem> ClassItems(string firstText)
        {
            var list = _context.SchoolGradeClasses
                .OrderBy(c => c.SchoolYear).ThenBy(c => c.GradeName).ThenBy(c => c.ClassName)
                .Select(c => new SelectListItem
                {
                    Text = c.GradeName + " - " + c.ClassName + " (" + c.SchoolYear + ")",
                    Value = c.ID.ToString()
                }).ToList();
            list.Insert(0, new SelectListItem { Text = firstText, Value = "0" });
            return list;
        }

        // Lớp theo năm học (nếu chưa chọn năm học thì lấy tất cả)
        private List<SelectListItem> ClassItemsByYear(string firstText, string? year)
        {
            var q = _context.SchoolGradeClasses.AsQueryable();
            if (!string.IsNullOrEmpty(year))
                q = q.Where(c => c.SchoolYear == year);

            var list = q.OrderBy(c => c.GradeName).ThenBy(c => c.ClassName)
                .Select(c => new SelectListItem
                {
                    Text = c.ClassName + " (" + c.SchoolYear + ")",
                    Value = c.ID.ToString()
                }).ToList();
            list.Insert(0, new SelectListItem { Text = firstText, Value = "0" });
            return list;
        }

        private static void MarkSelected(List<SelectListItem> items, int? value)
        {
            foreach (var i in items) i.Selected = i.Value == (value ?? 0).ToString();
        }

        // Danh sách cho form Create và Edit
        private void LoadLists(tblScore model)
        {
            ViewBag.StudentList = StudentItems(model.StudentID);
            ViewBag.SubjectList = SubjectItems(model.SubjectID);
            ViewBag.SemesterList = SemesterItems("--- Chọn học kỳ ---");
            ViewBag.ScoreTypeList = ScoreTypeItems("--- Chọn loại điểm ---");
        }

        // Học kỳ đang chọn ở thanh trên (Session), không có thì dùng học kỳ hiện hành
        private tblSemester? SelectedSemester()
        {
            var selId = HttpContext.Session.GetInt32("SemesterID");
            return (selId != null ? _context.Semesters.FirstOrDefault(s => s.SemesterID == selId) : null)
                   ?? _context.Semesters.FirstOrDefault(s => s.IsCurrent);
        }

        // ===== READ: danh sách các đầu điểm (có lọc) =====
        // all=true: xem tất cả học kỳ
        public IActionResult Index(string? year, string? semester, int? classId, int? subjectId,
                                   int? scoreTypeId, string? keyword, bool all = false, int page = 1)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            // Mặc định: học kỳ đang chọn ở thanh trên, trừ khi người dùng đã tự lọc hoặc bấm "Xem tất cả"
            bool userFiltered = Request.Query.ContainsKey("year") || Request.Query.ContainsKey("semester");
            if (!all && !userFiltered)
            {
                var cur = SelectedSemester();
                if (cur != null) { year = cur.SchoolYear; semester = cur.SemesterName; }
            }

            var q = _context.Scores
                .Include(s => s.Student).ThenInclude(st => st!.SchoolGradeClass)
                .Include(s => s.Subject)
                .Include(s => s.Semester)
                .Include(s => s.ScoreType)
                .AsQueryable();

            if (!string.IsNullOrEmpty(year))
                q = q.Where(s => s.Semester!.SchoolYear == year);
            if (!string.IsNullOrEmpty(semester))
                q = q.Where(s => s.Semester!.SemesterName == semester);
            if (classId.HasValue && classId > 0)
                q = q.Where(s => s.Student!.ClassID == classId);
            if (subjectId.HasValue && subjectId > 0)
                q = q.Where(s => s.SubjectID == subjectId);
            if (scoreTypeId.HasValue && scoreTypeId > 0)
                q = q.Where(s => s.ScoreTypeID == scoreTypeId);
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim();
                q = q.Where(s => s.Student!.FullName!.Contains(kw) || s.Student!.StudentCode!.Contains(kw));
            }

            int total = q.Count();
            const int pageSize = 30;
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Min(Math.Max(1, page), totalPages);

            var list = q.OrderBy(s => s.Student!.FullName)
                        .ThenBy(s => s.SemesterID)
                        .ThenBy(s => s.Subject!.SubjectName)
                        .ThenBy(s => s.ScoreTypeID)
                        .ThenBy(s => s.ScoreID)
                        .Skip((page - 1) * pageSize).Take(pageSize)
                        .ToList();

            var classFilter = ClassItemsByYear("--- Tất cả lớp ---", year);
            var subjectFilter = SubjectItems(); subjectFilter[0].Text = "--- Tất cả môn ---";
            var typeFilter = ScoreTypeItems("--- Tất cả loại điểm ---");
            MarkSelected(classFilter, classId);
            MarkSelected(subjectFilter, subjectId);
            MarkSelected(typeFilter, scoreTypeId);

            ViewBag.Years = _context.Semesters.Where(s => s.SchoolYear != null)
                                .Select(s => s.SchoolYear!).Distinct()
                                .OrderByDescending(x => x).ToList();
            ViewBag.Year = year;
            ViewBag.Semester = semester;
            ViewBag.ClassFilter = classFilter;
            ViewBag.SubjectFilter = subjectFilter;
            ViewBag.TypeFilter = typeFilter;
            ViewBag.Keyword = keyword;
            ViewBag.Total = total;
            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;

            return View(list);
        }

        // ===== Bảng điểm tổng hợp: Năm học -> Học kỳ -> Lớp =====
        // Điểm TB môn = SUM(điểm × hệ số) / SUM(hệ số)
        // Điểm TB chung = trung bình các điểm TB môn
        public IActionResult Summary(string? year, int? classId, int? semesterId)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            // Mặc định: học kỳ đang chọn ở thanh trên
            if (!semesterId.HasValue || semesterId == 0)
                semesterId = SelectedSemester()?.SemesterID;

            // Năm học suy ra từ học kỳ nếu chưa chọn
            var semObj = _context.Semesters.FirstOrDefault(s => s.SemesterID == semesterId);
            if (string.IsNullOrEmpty(year)) year = semObj?.SchoolYear;

            // Học kỳ thuộc năm đã chọn
            var semesterFilter = _context.Semesters
                .Where(s => s.SchoolYear == year)
                .OrderBy(s => s.SemesterName)
                .Select(s => new SelectListItem { Text = s.SemesterName, Value = s.SemesterID.ToString() })
                .ToList();
            // Học kỳ đang chọn không thuộc năm này thì lấy học kỳ đầu tiên của năm
            if (!semesterFilter.Any(x => x.Value == (semesterId ?? 0).ToString()) && semesterFilter.Count > 0)
                semesterId = int.Parse(semesterFilter[0].Value);
            MarkSelected(semesterFilter, semesterId);

            // Lớp thuộc năm đã chọn
            var classFilter = ClassItemsByYear("--- Chọn lớp ---", year);
            MarkSelected(classFilter, classId);

            ViewBag.Years = _context.Semesters.Where(s => s.SchoolYear != null)
                                .Select(s => s.SchoolYear!).Distinct().OrderByDescending(x => x).ToList();
            ViewBag.Year = year;
            ViewBag.ClassFilter = classFilter;
            ViewBag.SemesterFilter = semesterFilter;

            var vm = new ScoreSummaryViewModel { ClassId = classId ?? 0, SemesterId = semesterId ?? 0 };

            if (classId > 0 && semesterId > 0)
            {
                var students = _context.Students
                    .Where(s => s.ClassID == classId && s.IsActive)
                    .OrderBy(s => s.FullName).ToList();
                var studentIds = students.Select(s => s.StudentID).ToList();

                var scores = _context.Scores
                    .Include(s => s.ScoreType)
                    .Where(s => s.SemesterID == semesterId && studentIds.Contains(s.StudentID))
                    .ToList();

                var subjectIds = scores.Select(s => s.SubjectID).Distinct().ToList();
                vm.Subjects = _context.Subjects
                    .Where(s => subjectIds.Contains(s.SubjectID))
                    .OrderBy(s => s.SubjectName).ToList();

                foreach (var st in students)
                {
                    var row = new ScoreSummaryRow { StudentID = st.StudentID, StudentCode = st.StudentCode, FullName = st.FullName };
                    var avgs = new List<decimal>();

                    foreach (var sub in vm.Subjects)
                    {
                        var items = scores.Where(x => x.StudentID == st.StudentID && x.SubjectID == sub.SubjectID).ToList();
                        decimal weight = items.Sum(x => (decimal)(x.ScoreType?.Coefficient ?? 1));
                        if (weight > 0)
                        {
                            decimal avg = Math.Round(items.Sum(x => x.ScoreValue * (x.ScoreType?.Coefficient ?? 1)) / weight, 2);
                            row.SubjectAvg[sub.SubjectID] = avg;
                            avgs.Add(avg);
                        }
                        else
                        {
                            row.SubjectAvg[sub.SubjectID] = null;
                        }
                    }

                    if (avgs.Count > 0)
                        row.Overall = Math.Round(avgs.Average(), 2);

                    vm.Rows.Add(row);
                }
            }

            return View(vm);
        }

        // ===== CREATE =====
        public IActionResult Create()
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var model = new tblScore
            {
                SemesterID = SelectedSemester()?.SemesterID ?? 0
            };
            LoadLists(model);
            return View(model);
        }

        [HttpPost]
        public IActionResult Create(tblScore model)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            model.Note = model.Note?.Trim();
            ValidateScore(model);

            if (ModelState.IsValid)
            {
                _context.Scores.Add(model);   // CreatedDate do SQL Server tự gán
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            LoadLists(model);
            return View(model);
        }

        public IActionResult Edit(long? id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            if (id == null || id == 0)
                return NotFound();

            var model = _context.Scores.Find(id);
            if (model == null)
                return NotFound();

            LoadLists(model);
            return View(model);
        }

        [HttpPost]
        public IActionResult Edit(tblScore model)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            model.Note = model.Note?.Trim();
            ValidateScore(model);

            if (ModelState.IsValid)
            {
                var entity = _context.Scores.Find(model.ScoreID);
                if (entity == null)
                    return NotFound();

                // Chỉ cập nhật các cột cho phép sửa (giữ nguyên TeacherID, CreatedDate)
                entity.StudentID = model.StudentID;
                entity.SubjectID = model.SubjectID;
                entity.SemesterID = model.SemesterID;
                entity.ScoreTypeID = model.ScoreTypeID;
                entity.ScoreValue = model.ScoreValue;
                entity.Note = model.Note;
                entity.UpdatedDate = DateTime.Now;
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            LoadLists(model);
            return View(model);
        }

        // ===== DELETE =====
        public IActionResult Delete(long? id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            if (id == null || id == 0)
                return NotFound();

            var model = _context.Scores
                .Include(s => s.Student)
                .Include(s => s.Subject)
                .Include(s => s.Semester)
                .Include(s => s.ScoreType)
                .FirstOrDefault(s => s.ScoreID == id);
            if (model == null)
                return NotFound();

            return View(model);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(long id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var model = _context.Scores.Find(id);
            if (model == null)
                return NotFound();

            _context.Scores.Remove(model);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        // ===== Hỗ trợ =====
        private void ValidateScore(tblScore model)
        {
            if (model.StudentID <= 0)
                ModelState.AddModelError("StudentID", "Vui lòng chọn học sinh");
            if (model.SubjectID <= 0)
                ModelState.AddModelError("SubjectID", "Vui lòng chọn môn học");
            if (model.SemesterID <= 0)
                ModelState.AddModelError("SemesterID", "Vui lòng chọn học kỳ");
            if (model.ScoreTypeID <= 0)
                ModelState.AddModelError("ScoreTypeID", "Vui lòng chọn loại điểm");
        }
    }
}