using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AuthorizeRole("Admin")]
    public class MenuController : Controller
    {
        private readonly DataContext _context;
        public MenuController(DataContext context) { _context = context; }

        private void LoadParents()
        {
            var list = _context.Menus
                .Where(m => m.ItemLevel == 1)
                .OrderBy(m => m.ItemOrder)
                .Select(m => new SelectListItem { Text = m.ItemName, Value = m.TeacherMenuID.ToString() })
                .ToList();
            list.Insert(0, new SelectListItem { Text = "--- Không có (mục cấp 1) ---", Value = "0" });
            ViewBag.mnList = list;
        }

        public IActionResult Index()
        {
            var list = _context.Menus
                .OrderBy(m => m.ItemLevel == 1 ? m.TeacherMenuID : m.ParentLevel)
                .ThenBy(m => m.ItemLevel).ThenBy(m => m.ItemOrder)
                .ToList();
            return View(list);
        }

        public IActionResult Create()
        {
            LoadParents();
            return View(new tblMenu { ItemLevel = 1, ParentLevel = 0, ItemOrder = 1, IsActive = true });
        }

        [HttpPost]
        public IActionResult Create(tblMenu mn)
        {
            if (ModelState.IsValid)
            {
                mn.ItemLevel = mn.ParentLevel == 0 ? 1 : 2;
                _context.Menus.Add(mn);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            LoadParents();
            return View(mn);
        }

        public IActionResult Edit(int? id)
        {
            if (id == null || id == 0) return NotFound();
            var mn = _context.Menus.Find(id);
            if (mn == null) return NotFound();
            LoadParents();
            return View(mn);
        }

        [HttpPost]
        public IActionResult Edit(tblMenu mn)
        {
            if (ModelState.IsValid)
            {
                mn.ItemLevel = mn.ParentLevel == 0 ? 1 : 2;
                _context.Menus.Update(mn);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            LoadParents();
            return View(mn);
        }

        public IActionResult Delete(int? id)
        {
            if (id == null || id == 0) return NotFound();
            var mn = _context.Menus.Find(id);
            if (mn == null) return NotFound();
            return View(mn);
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            var mn = _context.Menus.Find(id);
            if (mn == null) return NotFound();

            var children = _context.Menus.Where(m => m.ParentLevel == id).ToList();
            _context.Menus.RemoveRange(children);
            _context.Menus.Remove(mn);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}