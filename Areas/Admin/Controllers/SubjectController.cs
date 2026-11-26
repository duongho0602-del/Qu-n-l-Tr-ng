using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class SubjectController : Controller
    {
        private readonly DataContext _context;

        public SubjectController(DataContext context)
        {
            _context = context;
        }

        // 1. READ: Danh sách môn học
        public IActionResult Index()
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var list = _context.Subjects.OrderBy(s => s.SubjectCode).ToList();
            return View(list);
        }

        // 2. CREATE
        public IActionResult Create()
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            return View(new tblSubject());
        }

        [HttpPost]
        public IActionResult Create(tblSubject model)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            model.SubjectCode = model.SubjectCode?.Trim().ToUpper();
            model.SubjectName = model.SubjectName?.Trim();

            if (ModelState.IsValid && IsDuplicateCode(model))
                ModelState.AddModelError("SubjectCode", "Mã môn đã tồn tại");

            if (ModelState.IsValid)
            {
                _context.Subjects.Add(model);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(model);
        }

       
        public IActionResult Edit(int? id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            if (id == null || id == 0)
                return NotFound();

            var model = _context.Subjects.Find(id);
            if (model == null)
                return NotFound();

            return View(model);
        }

        [HttpPost]
        public IActionResult Edit(tblSubject model)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            model.SubjectCode = model.SubjectCode?.Trim().ToUpper();
            model.SubjectName = model.SubjectName?.Trim();

            if (ModelState.IsValid && IsDuplicateCode(model))
                ModelState.AddModelError("SubjectCode", "Mã môn đã tồn tại");

            if (ModelState.IsValid)
            {
                _context.Subjects.Update(model);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(model);
        }

        // 4. DELETE
        public IActionResult Delete(int? id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            if (id == null || id == 0)
                return NotFound();

            var model = _context.Subjects.Find(id);
            if (model == null)
                return NotFound();

            return View(model);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var model = _context.Subjects.Find(id);
            if (model == null)
                return NotFound();

            // Môn đã có điểm thì không cho xóa (tblScore và tblTimetable đều có khóa ngoại tới tblSubject)
            if (_context.Scores.Any(s => s.SubjectID == id))
            {
                Functions.Message = "Không thể xóa môn \"" + model.SubjectName + "\" vì đã có điểm của học sinh. Hãy chuyển sang trạng thái Ẩn.";
                return RedirectToAction("Index");
            }

            try
            {
                _context.Subjects.Remove(model);
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                Functions.Message = "Không thể xóa môn \"" + model.SubjectName + "\" vì đang được dùng ở dữ liệu khác (ví dụ thời khóa biểu). Hãy chuyển sang trạng thái Ẩn.";
            }
            return RedirectToAction("Index");
        }
       

        private bool IsDuplicateCode(tblSubject model)
        {
            return _context.Subjects.Any(s => s.SubjectCode == model.SubjectCode && s.SubjectID != model.SubjectID);
        }
    }
}