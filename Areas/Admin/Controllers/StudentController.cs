using aznews.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class StudentController : Controller
    {
        private readonly DataContext _context;
        public StudentController(DataContext context) { _context = context; }

        // Nạp danh sách lớp cho form Thêm/Sửa (hiện đầy đủ lớp - khối - năm học)
        private void LoadClasses(int? selectedId = null)
        {
            var list = _context.SchoolGradeClasses
                .OrderBy(c => c.SchoolYear).ThenBy(c => c.GradeName).ThenBy(c => c.ClassName)
                .Select(c => new
                {
                    c.ID,
                    Text = c.ClassName + " - " + c.GradeName + " (" + c.SchoolYear + ")"
                })
                .ToList();
            ViewBag.ClassList = new SelectList(list, "ID", "Text", selectedId);
        }

        public IActionResult Index(string? keyword, string? schoolYear, int? classId)
        {
            var q = _context.Students
                .Include(s => s.SchoolGradeClass)
                .AsQueryable();

            // Lọc theo năm học
            if (!string.IsNullOrEmpty(schoolYear))
                q = q.Where(s => s.SchoolGradeClass != null && s.SchoolGradeClass.SchoolYear == schoolYear);

            // Lọc theo lớp
            if (classId.HasValue)
                q = q.Where(s => s.ClassID == classId.Value);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();
                q = q.Where(s => (s.FullName != null && s.FullName.Contains(keyword))
                              || (s.StudentCode != null && s.StudentCode.Contains(keyword))
                              || (s.Phone != null && s.Phone.Contains(keyword)));
            }

            // Danh sách năm học (mới nhất lên đầu)
            var years = _context.SchoolGradeClasses
                .Where(c => c.SchoolYear != null)
                .Select(c => c.SchoolYear!)
                .Distinct()
                .OrderByDescending(y => y)
                .ToList();
            ViewBag.YearList = new SelectList(years, schoolYear);

            // Danh sách lớp để lọc: chỉ lớp thuộc năm đã chọn, tên ngắn gọn
            var classQuery = _context.SchoolGradeClasses.AsQueryable();
            if (!string.IsNullOrEmpty(schoolYear))
                classQuery = classQuery.Where(c => c.SchoolYear == schoolYear);

            var classes = classQuery
                .OrderBy(c => c.GradeName).ThenBy(c => c.ClassName)
                .Select(c => new { c.ID, Text = c.ClassName })
                .ToList();
            ViewBag.ClassFilterList = new SelectList(classes, "ID", "Text", classId);

            ViewData["Keyword"] = keyword;
            return View(q.OrderBy(s => s.StudentCode).ToList());
        }

        public IActionResult Create()
        {
            LoadClasses();
            return View(new tblStudent());
        }

        [HttpPost]
        public IActionResult Create(tblStudent model)
        {
            if (_context.Students.Any(s => s.StudentCode == model.StudentCode))
                ModelState.AddModelError("StudentCode", "Mã học sinh đã tồn tại");

            if (!ModelState.IsValid)
            {
                LoadClasses(model.ClassID);
                return View(model);
            }

            _context.Students.Add(model);
            _context.SaveChanges();
            TempData["Success"] = "Đã thêm học sinh.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Edit(int? id)
        {
            if (id == null) return NotFound();
            var s = _context.Students.Find(id);
            if (s == null) return NotFound();
            LoadClasses(s.ClassID);
            return View(s);
        }

        [HttpPost]
        public IActionResult Edit(tblStudent model)
        {
            if (_context.Students.Any(s => s.StudentCode == model.StudentCode && s.StudentID != model.StudentID))
                ModelState.AddModelError("StudentCode", "Mã học sinh đã tồn tại");

            if (!ModelState.IsValid)
            {
                LoadClasses(model.ClassID);
                return View(model);
            }

            _context.Students.Update(model);
            _context.SaveChanges();
            TempData["Success"] = "Đã cập nhật học sinh.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Delete(int? id)
        {
            if (id == null) return NotFound();
            var s = _context.Students.Find(id);
            return s == null ? NotFound() : View(s);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int StudentID)
        {
            var s = _context.Students.Find(StudentID);
            if (s == null) return NotFound();

            bool hasData = _context.Scores.Any(x => x.StudentID == StudentID);

            if (hasData)
            {
                s.IsActive = false;
                _context.SaveChanges();
                TempData["Success"] = "Học sinh đã có điểm nên chỉ chuyển sang trạng thái Ngưng.";
            }
            else
            {
                _context.Students.Remove(s);
                _context.SaveChanges();
                TempData["Success"] = "Đã xóa học sinh.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}