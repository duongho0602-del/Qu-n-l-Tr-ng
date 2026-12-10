using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace aznews.Controllers
{
    public class ScoreController : Controller
    {
        private readonly DataContext _context;

        public ScoreController(DataContext context)
        {
            _context = context;
        }

        // ===== Giáo viên hiện tại & các môn được dạy =====

        // TeacherID (bảng tblTeacher) của tài khoản giáo viên đang đăng nhập; chưa có hồ sơ thì null
        private int? CurrentTeacherId()
        {
            int uid = Functions.TeacherUserID;
            return _context.Teachers
                .Where(t => t.TeacherUserID == uid)
                .Select(t => (int?)t.TeacherID)
                .FirstOrDefault();
        }

        private List<int>? _mySubjectIds;

        // Danh sách SubjectID mà giáo viên này được dạy.
        private List<int> MySubjectIds => _mySubjectIds ??= LoadMySubjectIds();

        private List<int> LoadMySubjectIds()
        {
            int uid = Functions.TeacherUserID;

            // Tên các môn giáo viên này được xếp trong thời khóa biểu
            var names = _context.Timetables
                .Where(x => x.TeacherUserID == uid && x.SubjectName != null)
                .Select(x => x.SubjectName!)
                .Distinct()
                .ToList();

            // Đổi từ tên môn sang SubjectID để lọc điểm
#pragma warning disable CS8604 // Possible null reference argument.
            return _context.Subjects
                .Where(s => names.Contains(s.SubjectName))
                .Select(s => s.SubjectID)
                .ToList();
#pragma warning restore CS8604 // Possible null reference argument.
        }

        private bool CanManageSubject(int subjectId) => MySubjectIds.Contains(subjectId);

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

        // Chỉ các môn giáo viên được dạy (cộng môn hiện tại của điểm đang sửa)
        private List<SelectListItem> SubjectItems(int? currentId = null)
        {
            var mine = MySubjectIds;
            var list = _context.Subjects
                .Where(s => (s.IsActive && mine.Contains(s.SubjectID)) || s.SubjectID == currentId)
                .OrderBy(s => s.SubjectName)
                .Select(s => new SelectListItem { Text = s.SubjectName, Value = s.SubjectID.ToString() })
                .ToList();
            list.Insert(0, new SelectListItem { Text = "--- Chọn môn học ---", Value = "0" });
            return list;
        }

        private List<SelectListItem> YearItems(string firstText, string? selected)
        {
            var list = _context.Semesters
                .Select(s => s.SchoolYear)
                .Distinct()
                .OrderByDescending(y => y)
                .ToList()
                .Select(y => new SelectListItem { Text = y, Value = y, Selected = y == selected })
                .ToList();
            list.Insert(0, new SelectListItem { Text = firstText, Value = "", Selected = string.IsNullOrEmpty(selected) });
            return list;
        }

        private List<SelectListItem> SemesterItems(string firstText, string? schoolYear = null)
        {
            var q = _context.Semesters.AsQueryable();
            if (!string.IsNullOrEmpty(schoolYear))
                q = q.Where(s => s.SchoolYear == schoolYear);

            var list = q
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

        private List<SelectListItem> ClassItems(string firstText, string? schoolYear = null)
        {
            var q = _context.SchoolGradeClasses.AsQueryable();
            if (!string.IsNullOrEmpty(schoolYear))
                q = q.Where(c => c.SchoolYear == schoolYear);

            var list = q
                .OrderBy(c => c.SchoolYear).ThenBy(c => c.GradeName).ThenBy(c => c.ClassName)
                .Select(c => new SelectListItem
                {
                    Text = c.GradeName + " - " + c.ClassName + " (" + c.SchoolYear + ")",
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

        // ===== READ: danh sách các đầu điểm (có lọc) =====
        public IActionResult Index(string? schoolYear, int? semesterId, int? classId, int? subjectId,
                                   int? scoreTypeId, string? keyword, bool all = false)
        {
            if (!Functions.IsTeacherLogin())
                return RedirectToAction("Index", "Login");

            if (all)
            {
                // "Xem tất cả": bỏ mọi bộ lọc (vẫn chỉ trong phạm vi môn mình dạy)
                schoolYear = null;
                semesterId = classId = subjectId = scoreTypeId = null;
                keyword = null;
            }
            else if (Request.Query.Count == 0)
            {
                // Vào trang lần đầu => mặc định năm học + học kỳ hiện tại
                var cur = _context.Semesters.FirstOrDefault(s => s.IsCurrent);
                if (cur != null)
                {
                    schoolYear = cur.SchoolYear;
                    semesterId = cur.SemesterID;
                }
            }

            // Đổi năm học thì học kỳ / lớp của năm cũ không còn hợp lệ
            if (!string.IsNullOrEmpty(schoolYear))
            {
                if (semesterId > 0 && !_context.Semesters.Any(s => s.SemesterID == semesterId && s.SchoolYear == schoolYear))
                    semesterId = 0;
                if (classId > 0 && !_context.SchoolGradeClasses.Any(c => c.ID == classId && c.SchoolYear == schoolYear))
                    classId = 0;
            }

            var mine = MySubjectIds;

            var q = _context.Scores
                .Include(s => s.Student).ThenInclude(st => st!.SchoolGradeClass)
                .Include(s => s.Subject)
                .Include(s => s.Semester)
                .Include(s => s.ScoreType)
                .Where(s => mine.Contains(s.SubjectID))   // chỉ môn mình dạy
                .AsQueryable();

            if (!string.IsNullOrEmpty(schoolYear))
                q = q.Where(s => s.Semester!.SchoolYear == schoolYear);
            if (semesterId > 0)
                q = q.Where(s => s.SemesterID == semesterId);
            if (classId > 0)
                q = q.Where(s => s.Student!.ClassID == classId);
            if (subjectId > 0)
                q = q.Where(s => s.SubjectID == subjectId);
            if (scoreTypeId > 0)
                q = q.Where(s => s.ScoreTypeID == scoreTypeId);
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim();
                q = q.Where(s => s.Student!.FullName!.Contains(kw) || s.Student!.StudentCode!.Contains(kw));
            }

            var list = q.OrderBy(s => s.Student!.FullName)
                        .ThenBy(s => s.SemesterID)
                        .ThenBy(s => s.Subject!.SubjectName)
                        .ThenBy(s => s.ScoreTypeID)
                        .ThenBy(s => s.ScoreID)
                        .ToList();

            var yearFilter = YearItems("--- Tất cả năm học ---", schoolYear);
            var semesterFilter = SemesterItems("--- Tất cả học kỳ ---", schoolYear);
            var classFilter = ClassItems("--- Tất cả lớp ---", schoolYear);
            var subjectFilter = SubjectItems();
            subjectFilter[0].Text = "--- Tất cả môn của tôi ---";
            var typeFilter = ScoreTypeItems("--- Tất cả loại điểm ---");
            MarkSelected(semesterFilter, semesterId);
            MarkSelected(classFilter, classId);
            MarkSelected(subjectFilter, subjectId);
            MarkSelected(typeFilter, scoreTypeId);

            ViewBag.YearFilter = yearFilter;
            ViewBag.SemesterFilter = semesterFilter;
            ViewBag.ClassFilter = classFilter;
            ViewBag.SubjectFilter = subjectFilter;
            ViewBag.TypeFilter = typeFilter;
            ViewBag.Keyword = keyword;
            ViewBag.Total = list.Count;
            ViewBag.NoSubject = mine.Count == 0;

            return View(list);
        }

        // ===== Bảng điểm tổng hợp: Năm học -> Học kỳ -> Lớp =====
        // Điểm TB môn = SUM(điểm × hệ số) / SUM(hệ số)  (giống view vw_SubjectAverage)
        // Điểm TB chung = trung bình các điểm TB môn   (giống view vw_SemesterAverage)
        public IActionResult Summary(string? schoolYear, int? classId, int? semesterId)
        {
            if (!Functions.IsTeacherLogin())
                return RedirectToAction("Index", "Login");

            // Mặc định: học kỳ hiện hành
            if (!semesterId.HasValue || semesterId == 0)
                semesterId = _context.Semesters.Where(s => s.IsCurrent).Select(s => (int?)s.SemesterID).FirstOrDefault();

            // Năm học suy ra từ học kỳ nếu chưa chọn
            var semObj = _context.Semesters.FirstOrDefault(s => s.SemesterID == semesterId);
            if (string.IsNullOrEmpty(schoolYear)) schoolYear = semObj?.SchoolYear;

            // Học kỳ thuộc năm đã chọn
            var semesterFilter = _context.Semesters
                .Where(s => s.SchoolYear == schoolYear)
                .OrderBy(s => s.SemesterName)
                .Select(s => new SelectListItem { Text = s.SemesterName, Value = s.SemesterID.ToString() })
                .ToList();
            // Học kỳ đang chọn không thuộc năm này thì lấy học kỳ đầu của năm
            if (!semesterFilter.Any(x => x.Value == (semesterId ?? 0).ToString()) && semesterFilter.Count > 0)
                semesterId = int.Parse(semesterFilter[0].Value);
            MarkSelected(semesterFilter, semesterId);

            // Lớp thuộc năm đã chọn (lớp của năm khác thì bỏ chọn)
            if (classId > 0 && !_context.SchoolGradeClasses.Any(c => c.ID == classId && c.SchoolYear == schoolYear))
                classId = 0;
            var classFilter = ClassItems("--- Chọn lớp ---", schoolYear);
            MarkSelected(classFilter, classId);

            ViewBag.Years = _context.Semesters.Where(s => s.SchoolYear != null)
                                .Select(s => s.SchoolYear!).Distinct().OrderByDescending(x => x).ToList();
            ViewBag.Year = schoolYear;
            ViewBag.ClassFilter = classFilter;
            ViewBag.SemesterFilter = semesterFilter;

            var vm = new ScoreSummaryViewModel { ClassId = classId ?? 0, SemesterId = semesterId ?? 0 };

            if (classId > 0 && semesterId > 0)
            {
                var mine = MySubjectIds;

                var students = _context.Students
                    .Where(s => s.ClassID == classId && s.IsActive)
                    .OrderBy(s => s.FullName).ToList();
                var studentIds = students.Select(s => s.StudentID).ToList();

                var scores = _context.Scores
                    .Include(s => s.ScoreType)
                    .Where(s => s.SemesterID == semesterId
                                && studentIds.Contains(s.StudentID)
                                && mine.Contains(s.SubjectID))   // chỉ môn mình dạy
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
            if (!Functions.IsTeacherLogin())
                return RedirectToAction("Index", "Login");

            var model = new tblScore
            {
                SemesterID = _context.Semesters.Where(s => s.IsCurrent).Select(s => s.SemesterID).FirstOrDefault()
            };
            LoadLists(model);
            return View(model);
        }

        [HttpPost]
        public IActionResult Create(tblScore model)
        {
            if (!Functions.IsTeacherLogin())
                return RedirectToAction("Index", "Login");

            model.Note = model.Note?.Trim();
            ValidateScore(model);

            if (ModelState.IsValid)
            {
                model.TeacherID = CurrentTeacherId();
                _context.Scores.Add(model);   // CreatedDate do SQL Server tự gán
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            LoadLists(model);
            return View(model);
        }

        // ===== EDIT =====
        public IActionResult Edit(long? id)
        {
            if (!Functions.IsTeacherLogin())
                return RedirectToAction("Index", "Login");

            if (id == null || id == 0)
                return NotFound();

            var model = _context.Scores.Find(id);
            if (model == null)
                return NotFound();

            if (!CanManageSubject(model.SubjectID))
                return RedirectToAction("Index");   // không phải môn mình dạy

            LoadLists(model);
            return View(model);
        }

        [HttpPost]
        public IActionResult Edit(tblScore model)
        {
            if (!Functions.IsTeacherLogin())
                return RedirectToAction("Index", "Login");

            model.Note = model.Note?.Trim();
            ValidateScore(model);

            if (ModelState.IsValid)
            {
                var entity = _context.Scores.Find(model.ScoreID);
                if (entity == null)
                    return NotFound();

                if (!CanManageSubject(entity.SubjectID))
                    return RedirectToAction("Index");

                // Chỉ cập nhật các cột cho phép sửa (giữ nguyên TeacherID, CreatedDate)
                entity.StudentID = model.StudentID;
                entity.SubjectID = model.SubjectID;
                entity.SemesterID = model.SemesterID;
                entity.ScoreTypeID = model.ScoreTypeID;
                entity.ScoreValue = model.ScoreValue;
                entity.Note = model.Note;
                entity.TeacherID ??= CurrentTeacherId();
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
            if (!Functions.IsTeacherLogin())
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

            if (!CanManageSubject(model.SubjectID))
                return RedirectToAction("Index");

            return View(model);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(long id)
        {
            if (!Functions.IsTeacherLogin())
                return RedirectToAction("Index", "Login");

            var model = _context.Scores.Find(id);
            if (model == null)
                return NotFound();

            if (!CanManageSubject(model.SubjectID))
                return RedirectToAction("Index");

            _context.Scores.Remove(model);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        // ===== Hỗ trợ =====
        private void ValidateScore(tblScore model)
        {
            if (model.StudentID <= 0)
                ModelState.AddModelError("StudentID", "Vui lòng chọn học sinh");
            else if (!_context.Students.Any(s => s.StudentID == model.StudentID))
                ModelState.AddModelError("StudentID", "Học sinh không tồn tại");

            if (model.SubjectID <= 0)
                ModelState.AddModelError("SubjectID", "Vui lòng chọn môn học");
            else if (!CanManageSubject(model.SubjectID))
                ModelState.AddModelError("SubjectID", "Bạn không được phân công dạy môn này");

            if (model.SemesterID <= 0)
                ModelState.AddModelError("SemesterID", "Vui lòng chọn học kỳ");
            else if (!_context.Semesters.Any(s => s.SemesterID == model.SemesterID))
                ModelState.AddModelError("SemesterID", "Học kỳ không tồn tại");

            if (model.ScoreTypeID <= 0)
                ModelState.AddModelError("ScoreTypeID", "Vui lòng chọn loại điểm");
            else if (!_context.ScoreTypes.Any(t => t.ScoreTypeID == model.ScoreTypeID))
                ModelState.AddModelError("ScoreTypeID", "Loại điểm không tồn tại");

            if (model.ScoreValue < 0 || model.ScoreValue > 10)
                ModelState.AddModelError("ScoreValue", "Điểm phải nằm trong khoảng 0 – 10");
        }
    }
}