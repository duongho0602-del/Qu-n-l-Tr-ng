using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using aznews.Models;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class SemesterController : Controller
    {
        private readonly DataContext _db;
        public SemesterController(DataContext db) => _db = db;

        public async Task<IActionResult> Index()
            => View(await _db.Semesters
                .OrderByDescending(s => s.StartDate).ToListAsync());

        public IActionResult Create()
            => View("Form", new tblSemester
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddMonths(4)
            });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(tblSemester m)
        {
            await Validate(m);
            if (!ModelState.IsValid) return View("Form", m);

            if (m.IsCurrent) await ClearCurrent(0);
            _db.Semesters.Add(m);
            await _db.SaveChangesAsync();
            TempData["Msg"] = "Đã thêm học kỳ.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var m = await _db.Semesters.FindAsync(id);
            return m == null ? NotFound() : View("Form", m);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, tblSemester m)
        {
            if (id != m.SemesterID) return BadRequest();
            await Validate(m);
            if (!ModelState.IsValid) return View("Form", m);

            if (m.IsCurrent) await ClearCurrent(m.SemesterID);
            _db.Update(m);
            await _db.SaveChangesAsync();
            TempData["Msg"] = "Đã cập nhật học kỳ.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetCurrent(int id)
        {
            var m = await _db.Semesters.FindAsync(id);
            if (m == null) return NotFound();
            await ClearCurrent(id);
            m.IsCurrent = true;
            await _db.SaveChangesAsync();
            TempData["Msg"] = $"Đã đặt {m.SemesterName} ({m.SchoolYear}) làm học kỳ hiện tại.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (await _db.Timetables.AnyAsync(t => t.SemesterID == id))
            {
                TempData["Err"] = "Học kỳ đã có thời khóa biểu, không thể xóa.";
                return RedirectToAction(nameof(Index));
            }
            var m = await _db.Semesters.FindAsync(id);
            if (m != null)
            {
                _db.Semesters.Remove(m);
                await _db.SaveChangesAsync();
                TempData["Msg"] = "Đã xóa học kỳ.";
            }
            return RedirectToAction(nameof(Index));
        }

        // ---- helpers ----
        private async Task ClearCurrent(int exceptId)
        {
            var list = await _db.Semesters
                .Where(s => s.IsCurrent && s.SemesterID != exceptId).ToListAsync();
            list.ForEach(s => s.IsCurrent = false);
        }

        private async Task Validate(tblSemester m)
        {
            if (m.EndDate <= m.StartDate)
                ModelState.AddModelError(nameof(m.EndDate), "Ngày kết thúc phải sau ngày bắt đầu.");

            bool overlap = await _db.Semesters.AnyAsync(s =>
                s.SemesterID != m.SemesterID &&
                s.StartDate <= m.EndDate && m.StartDate <= s.EndDate);
            if (overlap)
                ModelState.AddModelError("", "Khoảng thời gian bị trùng với học kỳ khác.");

            bool dup = await _db.Semesters.AnyAsync(s =>
                s.SemesterID != m.SemesterID &&
                s.SchoolYear == m.SchoolYear && s.SemesterName == m.SemesterName);
            if (dup)
                ModelState.AddModelError("", "Học kỳ này của năm học đã tồn tại.");
        }
    }
}