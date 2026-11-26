using aznews.Models;
using Microsoft.AspNetCore.Mvc;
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

        // 1. READ: Hiển thị danh sách (Index)
        public IActionResult Index()
        {
            var list = _context.SchoolGradeClasses.ToList();
            return View(list);
        }

        // 2. CREATE: Hiển thị Form thêm mới (GET)
        public IActionResult Create()
        {
            return View();
        }

        // CREATE: Xử lý lưu thông tin (POST)
        [HttpPost]
        public IActionResult Create(tblSchoolGradeClass model)
        {
            // Kiểm tra xem dữ liệu gửi lên có hợp lệ không
            if (ModelState.IsValid)
            {
                _context.SchoolGradeClasses.Add(model);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            // Nếu không hợp lệ, in lỗi ra cửa sổ Output để xem vướng ở đâu
            foreach (var state in ModelState.Values)
            {
                foreach (var error in state.Errors)
                {
                    System.Diagnostics.Debug.WriteLine("Lỗi Validate: " + error.ErrorMessage);
                }
            }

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

            return View(model);
        }

        // EDIT: Xử lý cập nhật thông tin (POST)
        [HttpPost]
        public IActionResult Edit(tblSchoolGradeClass model)
        {
            if (ModelState.IsValid)
            {
                _context.SchoolGradeClasses.Update(model);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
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