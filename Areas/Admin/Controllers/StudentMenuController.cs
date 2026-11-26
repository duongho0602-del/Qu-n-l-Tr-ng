using aznews.Models;
using aznews.Utilities;
using aznews.Areas.Student.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AuthorizeRole("Admin")]
    public class StudentMenuController : Controller
    {
        private readonly DataContext _context;
        public StudentMenuController(DataContext context) { _context = context; }

        // Danh sách mục cha cho ô chọn
        private void LoadParents()
        {
            var list = _context.StudentMenus
                .Where(m => m.ItemLevel == 1)
                .OrderBy(m => m.ItemOrder)
                .Select(m => new SelectListItem { Text = m.ItemName, Value = m.StudentMenuID.ToString() })
                .ToList();
            list.Insert(0, new SelectListItem { Text = "--- Không có (mục cấp 1) ---", Value = "0" });
            ViewBag.mnList = list;
        }

        public IActionResult Index()
        {
            var list = _context.StudentMenus
                .OrderBy(m => m.ItemLevel == 1 ? m.StudentMenuID : m.ParentLevel)
                .ThenBy(m => m.ItemLevel).ThenBy(m => m.ItemOrder)
                .ToList();
            return View(list);
        }

        public IActionResult Create()
        {
            LoadParents();
            return View(new tblStudentMenu { ItemLevel = 1, ParentLevel = 0, ItemOrder = 1, AreaName = "Student", IsActive = true });
        }

        [HttpPost]
        public IActionResult Create(tblStudentMenu mn)
        {
            if (ModelState.IsValid)
            {
                mn.ItemLevel = mn.ParentLevel == 0 ? 1 : 2;
                _context.StudentMenus.Add(mn);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            LoadParents();
            return View(mn);
        }

        public IActionResult Edit(long? id)
        {
            if (id == null || id == 0) return NotFound();
            var mn = _context.StudentMenus.Find(id);
            if (mn == null) return NotFound();
            LoadParents();
            return View(mn);
        }

        [HttpPost]
        public IActionResult Edit(tblStudentMenu mn)
        {
            if (ModelState.IsValid)
            {
                mn.ItemLevel = mn.ParentLevel == 0 ? 1 : 2;
                _context.StudentMenus.Update(mn);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            LoadParents();
            return View(mn);
        }

        public IActionResult Delete(long? id)
        {
            if (id == null || id == 0) return NotFound();
            var mn = _context.StudentMenus.Find(id);
            if (mn == null) return NotFound();
            return View(mn);
        }

        [HttpPost]
        public IActionResult Delete(long id)
        {
            var mn = _context.StudentMenus.Find(id);
            if (mn == null) return NotFound();

            // Xóa luôn các mục con để không bị mồ côi
            var children = _context.StudentMenus.Where(m => m.ParentLevel == id).ToList();
            _context.StudentMenus.RemoveRange(children);
            _context.StudentMenus.Remove(mn);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}