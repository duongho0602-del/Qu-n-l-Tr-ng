using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class TeacherController : Controller
    {
        private readonly DataContext _context;
        private const string DefaultPassword = "123456";

        public TeacherController(DataContext context) { _context = context; }

        private TeacherUser NewAccount(tblTeacher t) => new TeacherUser
        {
            TeacherUserName = t.TeacherCode!.Trim().ToLower(),   // vd: gv001
            Email = t.Email,
            Password = Functions.MD5Password(DefaultPassword),
            IsActive = t.IsActive
        };

        public IActionResult Index(string? keyword, string? specialization)
        {
            var q = _context.Teachers.AsQueryable();

            if (!string.IsNullOrEmpty(specialization))
                q = q.Where(t => t.Specialization == specialization);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();
                q = q.Where(t => (t.FullName != null && t.FullName.Contains(keyword))
                              || (t.TeacherCode != null && t.TeacherCode.Contains(keyword))
                              || (t.Phone != null && t.Phone.Contains(keyword))
                              || (t.Email != null && t.Email.Contains(keyword)));
            }

            var specs = _context.Teachers
                .Where(t => t.Specialization != null && t.Specialization != "")
                .Select(t => t.Specialization!)
                .Distinct().OrderBy(s => s).ToList();
            ViewBag.SpecList = new SelectList(specs, specialization);

            // tên đăng nhập để hiện ở cột Tài khoản
            ViewBag.Accounts = _context.TeacherUsers
                .ToDictionary(u => u.TeacherUserID, u => u.TeacherUserName ?? "");

            ViewData["Keyword"] = keyword;
            return View(q.OrderBy(t => t.TeacherCode).ToList());
        }

        public IActionResult Create() => View(new tblTeacher());

        [HttpPost]
        public IActionResult Create(tblTeacher model)
        {
            if (_context.Teachers.Any(t => t.TeacherCode == model.TeacherCode))
                ModelState.AddModelError("TeacherCode", "Mã giáo viên đã tồn tại");

            var username = (model.TeacherCode ?? "").Trim().ToLower();
            if (_context.TeacherUsers.Any(u => u.TeacherUserName == username))
                ModelState.AddModelError("TeacherCode", "Tên đăng nhập trùng với mã này đã tồn tại");

            if (!ModelState.IsValid) return View(model);

            using var tx = _context.Database.BeginTransaction();
            var acc = NewAccount(model);
            _context.TeacherUsers.Add(acc);
            _context.SaveChanges();

            model.TeacherUserID = acc.TeacherUserID;
            _context.Teachers.Add(model);
            _context.SaveChanges();
            tx.Commit();

            TempData["Success"] = $"Đã thêm giáo viên. Tài khoản: {acc.TeacherUserName} / mật khẩu mặc định: {DefaultPassword}";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Edit(int? id)
        {
            if (id == null) return NotFound();
            var t = _context.Teachers.Find(id);
            return t == null ? NotFound() : View(t);
        }

        [HttpPost]
        public IActionResult Edit(tblTeacher model)
        {
            if (_context.Teachers.Any(t => t.TeacherCode == model.TeacherCode && t.TeacherID != model.TeacherID))
                ModelState.AddModelError("TeacherCode", "Mã giáo viên đã tồn tại");

            if (!ModelState.IsValid) return View(model);

            _context.Teachers.Update(model);

            // đồng bộ trạng thái và email sang tài khoản
            if (model.TeacherUserID != null)
            {
                var acc = _context.TeacherUsers.Find(model.TeacherUserID);
                if (acc != null)
                {
                    acc.IsActive = model.IsActive;
                    acc.Email = model.Email;
                }
            }
            _context.SaveChanges();
            TempData["Success"] = "Đã cập nhật giáo viên.";
            return RedirectToAction(nameof(Index));
        }

        // Tạo tài khoản cho tất cả giáo viên chưa có (chạy một lần cho 20 giáo viên hiện tại)
        [HttpPost]
        public IActionResult CreateAccounts()
        {
            var list = _context.Teachers
                .Where(t => t.TeacherUserID == null && t.TeacherCode != null).ToList();

            int created = 0;
            foreach (var t in list)
            {
                var username = t.TeacherCode!.Trim().ToLower();
                var acc = _context.TeacherUsers.FirstOrDefault(u => u.TeacherUserName == username);
                if (acc == null)
                {
                    acc = NewAccount(t);
                    _context.TeacherUsers.Add(acc);
                    _context.SaveChanges();
                    created++;
                }
                t.TeacherUserID = acc.TeacherUserID;
            }
            _context.SaveChanges();

            TempData["Success"] = $"Đã tạo {created} tài khoản. Mật khẩu mặc định: {DefaultPassword}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult ResetPassword(int id)
        {
            var t = _context.Teachers.Find(id);
            if (t?.TeacherUserID == null)
            {
                TempData["Error"] = "Giáo viên này chưa có tài khoản.";
                return RedirectToAction(nameof(Index));
            }
            var acc = _context.TeacherUsers.Find(t.TeacherUserID);
            if (acc != null)
            {
                acc.Password = Functions.MD5Password(DefaultPassword);
                _context.SaveChanges();
                TempData["Success"] = $"Đã đặt lại mật khẩu của {t.FullName} về {DefaultPassword}";
            }
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Delete(int? id)
        {
            if (id == null) return NotFound();
            var t = _context.Teachers.Find(id);
            return t == null ? NotFound() : View(t);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int TeacherID)
        {
            var t = _context.Teachers.Find(TeacherID);
            if (t == null) return NotFound();

            var userId = t.TeacherUserID;
            try
            {
                _context.Teachers.Remove(t);
                _context.SaveChanges();
                TempData["Success"] = "Đã xóa giáo viên (tài khoản được khóa).";
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();
                var again = _context.Teachers.Find(TeacherID);
                if (again != null)
                {
                    again.IsActive = false;
                    _context.SaveChanges();
                }
                TempData["Success"] = "Giáo viên đã có dữ liệu liên quan nên chỉ chuyển sang trạng thái Ngưng.";
            }

            // khóa tài khoản, không xóa vì thời khóa biểu có thể còn trỏ tới
            if (userId != null)
            {
                var acc = _context.TeacherUsers.Find(userId);
                if (acc != null) { acc.IsActive = false; _context.SaveChanges(); }
            }
            return RedirectToAction(nameof(Index));
        }
    }
}