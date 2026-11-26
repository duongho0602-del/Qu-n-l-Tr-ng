using Microsoft.AspNetCore.Mvc;
using aznews.Models;
using System.Linq;
using System;

namespace aznews.Controllers
{
    public class NotificationController : Controller
    {
        private readonly DataContext _context;

        public NotificationController(DataContext context)
        {
            _context = context;
        }

        // 1. Danh sách thông báo (giáo viên xem)
        public IActionResult Index()
        {
            var notifications = _context.Notifications
                .OrderByDescending(n => n.CreatedDate)
                .ToList();
            return View(notifications);
        }

        // 2. Form gửi thông báo
        [HttpGet]
        public IActionResult Create()
        {
            return View(new NotificationModel());
        }

        // 3. Lưu thông báo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(NotificationModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Sửa key "UserId" cho đúng với key bạn lưu Session trong LoginController
            model.SenderID = HttpContext.Session.GetInt32("UserId") ?? 0;
            model.CreatedDate = DateTime.Now;

            _context.Notifications.Add(model);
            _context.SaveChanges();

            TempData["Success"] = "Đã gửi thông báo thành công.";
            return RedirectToAction(nameof(Index));
        }

        // 4. Xem chi tiết (nút "Xem" và click vào tiêu đề)
        public IActionResult Details(int id)
        {
            var n = _context.Notifications.FirstOrDefault(x => x.NotificationId == id);
            if (n == null) return NotFound();
            return View(n);
        }
    }
}