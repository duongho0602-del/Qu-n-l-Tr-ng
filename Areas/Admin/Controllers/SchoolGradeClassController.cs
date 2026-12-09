using aznews.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class SchoolGradeClassController : Controller
    {
        private readonly DataContext _context;

        public SchoolGradeClassController(DataContext context)
        {
            _context = context;
        }

        // Danh sách năm học đang có trong mục Năm học - Học kỳ
        private List<string> YearList() =>
            _context.Semesters
                .Where(s => s.SchoolYear != null)
                .Select(s => s.SchoolYear!)
                .Distinct()
                .OrderByDescending(x => x)
                .ToList();

        // 1. READ: Hiển thị danh sách (có lọc theo năm học, học kỳ 1/2)
        public IActionResult Index(string? year, string? semester)
        {
            var q = _context.SchoolGradeClasses.AsQueryable();

            if (!string.IsNullOrEmpty(year))
                q = q.Where(c => c.SchoolYear == year);

            // Lọc theo học kỳ = lớp có thời khóa biểu trong học kỳ đó
            // (nếu đã chọn năm học thì chỉ xét học kỳ của năm học đó)
            if (!string.IsNullOrEmpty(semester))
            {
                var semIds = _context.Semesters
                    .Where(s => s.SemesterName == semester
                             && (string.IsNullOrEmpty(year) || s.SchoolYear == year))
                    .Select(s => s.SemesterID);

                var classIds = _context.Timetables
                    .Where(t => t.SemesterID != null && semIds.Contains(t.SemesterID.Value))
                    .Select(t => t.ClassID)
                    .Distinct();

                q = q.Where(c => classIds.Contains(c.ID));
            }

            ViewBag.Years = YearList();
            ViewBag.Year = year;
            ViewBag.Semester = semester;

            return View(q.OrderBy(c => c.ClassName).ToList());
        }

        // 2. CREATE: Hiển thị Form thêm mới (GET)
        public IActionResult Create()
        {
            ViewBag.Years = YearList();
            return View();
        }

        // CREATE: Xử lý lưu thông tin (POST)
        [HttpPost]
        public IActionResult Create(tblSchoolGradeClass model)
        {
            var years = YearList();
            if (string.IsNullOrEmpty(model.SchoolYear) || !years.Contains(model.SchoolYear))
                ModelState.AddModelError(nameof(model.SchoolYear),
                    "Năm học này chưa có trong mục Năm học - Học kỳ. Hãy thêm ở đó trước.");

            if (ModelState.IsValid)
            {
                _context.SchoolGradeClasses.Add(model);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            foreach (var state in ModelState.Values)
            {
                foreach (var error in state.Errors)
                {
                    System.Diagnostics.Debug.WriteLine("Lỗi Validate: " + error.ErrorMessage);
                }
            }

            ViewBag.Years = years;
            return View(model);
        }

        // 3. EDIT: Hiển thị Form chỉnh sửa (GET)
        public IActionResult Edit(int? id)
        {
            if (id == null || id == 0)
                return NotFound();

            var model = _context.SchoolGradeClasses.Find(id);
            if (model == null)
                return NotFound();

            ViewBag.Years = YearList();
            return View(model);
        }

        // EDIT: Xử lý cập nhật thông tin (POST)
        [HttpPost]
        public IActionResult Edit(tblSchoolGradeClass model)
        {
            var years = YearList();

            // Cho giữ nguyên năm học cũ của lớp (dữ liệu cũ), còn đổi thì phải chọn năm học có sẵn
            var oldYear = _context.SchoolGradeClasses.AsNoTracking()
                .Where(c => c.ID == model.ID).Select(c => c.SchoolYear).FirstOrDefault();
            bool unchanged = !string.IsNullOrEmpty(model.SchoolYear) && model.SchoolYear == oldYear;

            if (!unchanged && (string.IsNullOrEmpty(model.SchoolYear) || !years.Contains(model.SchoolYear)))
                ModelState.AddModelError(nameof(model.SchoolYear),
                    "Năm học này chưa có trong mục Năm học - Học kỳ. Hãy thêm ở đó trước.");

            if (ModelState.IsValid)
            {
                _context.SchoolGradeClasses.Update(model);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.Years = years;
            return View(model);
        }

        // 4. DELETE: Hiển thị Form xác nhận xóa (GET)
        public IActionResult Delete(int? id)
        {
            if (id == null || id == 0)
                return NotFound();

            var model = _context.SchoolGradeClasses.Find(id);
            if (model == null)
                return NotFound();

            return View(model);
        }

        // DELETE: Thực thi xóa bản ghi (POST)
        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            var model = _context.SchoolGradeClasses.Find(id);
            if (model == null)
                return NotFound();

            _context.SchoolGradeClasses.Remove(model);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}