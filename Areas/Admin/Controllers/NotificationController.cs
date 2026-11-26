using Microsoft.AspNetCore.Mvc;
using aznews.Models;
using System.Linq;
using System;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class NotificationController : Controller
    {
        private readonly DataContext _context;

        public NotificationController(DataContext context)
        {
            _context = context;
        }

        // 1. Hiển thị danh sách thông báo
        public IActionResult Index()
        {
            var list = _context.Notifications.OrderByDescending(n => n.CreatedDate).ToList();
            return View(list);
        }

        // 2. Giao diện tạo thông báo mới (GET)
        public IActionResult Create()
        {
            return View();
        }

        // 3. Xử lý lưu thông báo mới (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(NotificationModel model)
        {
            if (ModelState.IsValid)
            {
                model.CreatedDate = DateTime.Now;
                _context.Notifications.Add(model);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // 4. Giao diện sửa thông báo (GET)
        public IActionResult Edit(int id)
        {
            var item = _context.Notifications.Find(id);
            if (item == null)
            {
                return NotFound();
            }
            return View(item);
        }

        // 5. Xử lý cập nhật thông báo sau khi sửa (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(NotificationModel model)
        {
            if (ModelState.IsValid)
            {
                var existingItem = _context.Notifications.Find(model.NotificationId); // Hoặc NotificationId tùy theo khóa chính của bạn
                if (existingItem != null)
                {
                    existingItem.Title = model.Title;
                    existingItem.Content = model.Content;
                    // Giữ nguyên CreatedDate cũ hoặc cập nhật tùy ý bạn
                    
                    _context.Notifications.Update(existingItem);
                    _context.SaveChanges();
                }
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // 1. Hiển thị trang xác nhận xóa
        public IActionResult Delete(int? id)
        {
            if (id == null || id == 0)
                return NotFound();
                
            var notification = _context.Notifications.Find(id); // Hoặc tên DbSet tương ứng trong DataContext của bạn
            if (notification == null)
                return NotFound();
                
            return View(notification);
        }
        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            var delNotif = _context.Notifications.Find(id);
            if (delNotif == null)
                return NotFound();
                
            _context.Notifications.Remove(delNotif);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}