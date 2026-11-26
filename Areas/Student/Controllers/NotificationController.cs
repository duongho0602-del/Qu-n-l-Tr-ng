using Microsoft.AspNetCore.Mvc;
using aznews.Models;
using System.Linq;

namespace aznews.Areas.Student.Controllers
{
    [Area("Student")]
    public class NotificationController : Controller
    {
        private readonly DataContext _context; // Thay thế bằng tên DbContext thực tế của bạn

        public NotificationController(DataContext context)
        {
            _context = context;
        }

        // Hiển thị danh sách thông báo dành riêng cho học sinh
        public IActionResult Index()
        {
            // Lọc các thông báo có TargetType là "Student" hoặc "All"
            var notifications = _context.Notifications
                .Where(n => n.TargetType == "Student" || n.TargetType == "All")
                .OrderByDescending(n => n.CreatedDate)
                .ToList();

            return View(notifications);
        }

        // Xem chi tiết nội dung thông báo (Chỉ xem, không sửa/xóa)
        public IActionResult Details(int? id)
        {
            if (id == null) return NotFound();

            var notification = _context.Notifications.FirstOrDefault(n => n.NotificationId == id);
            if (notification == null) return NotFound();

            // Kiểm tra quyền xem (chỉ cho phép xem thông báo gửi Student hoặc All)
            if (notification.TargetType != "Student" && notification.TargetType != "All")
                return NotFound();

            return View(notification);
        }
    }
}