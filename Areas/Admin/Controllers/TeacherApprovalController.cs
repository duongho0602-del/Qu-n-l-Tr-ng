using System.Globalization;
using System.Text;
using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class TeacherApprovalController : Controller
    {
        private readonly DataContext _context;
        public TeacherApprovalController(DataContext context)
        {
            _context = context;
        }

        // ===================== DANH SÁCH YÊU CẦU =====================
        public IActionResult Index(string? status)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            status = (status ?? "pending").ToLower();
            if (status != "approved" && status != "rejected" && status != "all") status = "pending";

            var vm = new ApprovalIndexViewModel { Status = status };
            vm.PendingCount = _context.TeacherRegistrations.Count(r => r.Status == RegStatus.Pending);
            vm.ApprovedCount = _context.TeacherRegistrations.Count(r => r.Status == RegStatus.Approved);
            vm.RejectedCount = _context.TeacherRegistrations.Count(r => r.Status == RegStatus.Rejected);

            var qry = _context.TeacherRegistrations.AsQueryable();
            if (status == "pending") qry = qry.Where(r => r.Status == RegStatus.Pending);
            else if (status == "approved") qry = qry.Where(r => r.Status == RegStatus.Approved);
            else if (status == "rejected") qry = qry.Where(r => r.Status == RegStatus.Rejected);

            var list = qry.OrderByDescending(r => r.SubmittedDate).Take(200).ToList();
            var uids = list.Select(r => r.TeacherUserID).ToList();
            var users = _context.TeacherUsers.Where(u => uids.Contains(u.TeacherUserID))
                                .ToDictionary(u => u.TeacherUserID);

            foreach (var r in list)
            {
                users.TryGetValue(r.TeacherUserID, out var u);
                vm.Rows.Add(new ApprovalRow
                {
                    RegistrationID = r.RegistrationID,
                    TeacherUserID = r.TeacherUserID,
                    UserName = u?.TeacherUserName ?? "(tài khoản đã bị xóa)",
                    Email = u?.Email ?? "",
                    FullName = r.FullName,
                    Phone = r.Phone ?? "",
                    Specialization = r.Specialization ?? "",
                    TeacherCode = r.TeacherCode ?? "",
                    HasLinkedProfile = r.LinkedTeacherID.HasValue,
                    Status = r.Status,
                    SubmittedText = r.SubmittedDate.ToString("dd/MM/yyyy HH:mm")
                });
            }
            return View(vm);
        }

        // ===================== CHI TIẾT / KIỂM TRA =====================
        public IActionResult Detail(int? id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");
            if (id == null || id == 0) return NotFound();

            var vm = BuildDetail(id.Value);
            if (vm == null) return NotFound();
            return View(vm);
        }

        private ApprovalDetailViewModel? BuildDetail(int id)
        {
            var reg = _context.TeacherRegistrations.Find(id);
            if (reg == null) return null;

            var vm = new ApprovalDetailViewModel { Reg = reg };
            var user = _context.TeacherUsers.Find(reg.TeacherUserID);
            if (user == null) vm.AccountExists = false;
            else
            {
                vm.UserName = user.TeacherUserName ?? "";
                vm.Email = user.Email ?? "";
                vm.AccountActive = user.IsActive != false;
            }

            // Hồ sơ liên kết: theo mã khai báo (LinkedTeacherID) hoặc hồ sơ đã gắn với tài khoản (sau khi duyệt)
            tblTeacher? profile = reg.LinkedTeacherID.HasValue
                ? _context.Teachers.Find(reg.LinkedTeacherID.Value)
                : _context.Teachers.FirstOrDefault(t => t.TeacherUserID == reg.TeacherUserID);
            vm.Profile = profile;

            if (profile != null)
            {
                vm.NameMatches = Norm(profile.FullName) == Norm(reg.FullName);
                if (profile.TeacherUserID != null && profile.TeacherUserID != reg.TeacherUserID)
                    vm.ConflictMessage = "Hồ sơ này hiện đã được liên kết với một tài khoản khác nên không thể duyệt liên kết.";
            }
            else if (reg.LinkedTeacherID.HasValue)
            {
                vm.ConflictMessage = "Hồ sơ giáo viên mà người dùng đã liên kết không còn tồn tại.";
            }
            vm.SuggestedCode = !string.IsNullOrWhiteSpace(reg.TeacherCode)
                ? reg.TeacherCode!
                : "GV" + reg.TeacherUserID.ToString("D4");
            return vm;
        }

        // So sánh họ tên không phân biệt hoa thường, dấu và khoảng trắng thừa
        private static string Norm(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var d = s.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in d)
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        // ===================== DUYỆT =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Approve(int id, string? teacherCode)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var reg = _context.TeacherRegistrations.Find(id);
            if (reg == null) return NotFound();

            IActionResult Fail(string msg)
            {
                TempData["ApvErr"] = msg;
                return RedirectToAction("Detail", new { id });
            }

            if (reg.Status == RegStatus.Approved)
                return Fail("Yêu cầu này đã được duyệt trước đó.");

            var user = _context.TeacherUsers.Find(reg.TeacherUserID);
            if (user == null) return Fail("Tài khoản giáo viên không còn tồn tại.");

            tblTeacher? profile;
            if (reg.LinkedTeacherID.HasValue)
            {
                profile = _context.Teachers.Find(reg.LinkedTeacherID.Value);
                if (profile == null)
                    return Fail("Hồ sơ giáo viên mà người dùng liên kết không còn tồn tại. Hãy từ chối yêu cầu để họ đăng ký lại.");
                if (profile.TeacherUserID != null && profile.TeacherUserID != user.TeacherUserID)
                    return Fail("Hồ sơ giáo viên này đã được liên kết với tài khoản khác.");
                profile.TeacherUserID = user.TeacherUserID;
            }
            else
            {
                profile = _context.Teachers.FirstOrDefault(t => t.TeacherUserID == user.TeacherUserID);
                if (profile == null)
                {
                    // Chưa có hồ sơ: tạo mới từ thông tin khai báo
                    string code = (teacherCode ?? reg.TeacherCode ?? "").Trim();
                    if (code == "") code = "GV" + user.TeacherUserID.ToString("D4");
                    if (_context.Teachers.Any(t => t.TeacherCode == code))
                        return Fail("Mã giáo viên \"" + code + "\" đã tồn tại. Vui lòng nhập mã khác.");

                    profile = new tblTeacher
                    {
                        TeacherUserID = user.TeacherUserID,
                        TeacherCode = code,
                        FullName = reg.FullName,
                        Gender = (reg.Gender == "Nam" || reg.Gender == "Nữ" || reg.Gender == "Khác") ? reg.Gender : null,
                        DateOfBirth = reg.DateOfBirth,
                        Phone = reg.Phone,
                        Email = user.Email,
                        Address = reg.Address,
                        Specialization = reg.Specialization,
                        IsActive = true
                    };
                    _context.Teachers.Add(profile);
                }
            }

            user.IsActive = true;                          // cấp quyền sử dụng
            reg.Status = RegStatus.Approved;
            reg.ReviewedDate = DateTime.Now;
            reg.ReviewedBy = Functions.AdminUserName;
            reg.RejectReason = null;

            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();
                return Fail("Không thể duyệt vì dữ liệu bị trùng hoặc không hợp lệ (ví dụ mã giáo viên đã tồn tại).");
            }

            TempData["ApvMsg"] = "Đã duyệt tài khoản \"" + user.TeacherUserName + "\". Giáo viên có thể đăng nhập ngay.";
            return RedirectToAction("Index", new { status = "pending" });
        }

        // ===================== TỪ CHỐI =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reject(int id, string? reason)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var reg = _context.TeacherRegistrations.Find(id);
            if (reg == null) return NotFound();

            if (reg.Status != RegStatus.Pending)
            {
                TempData["ApvErr"] = "Chỉ có thể từ chối yêu cầu đang chờ duyệt.";
                return RedirectToAction("Detail", new { id });
            }
            reason = reason?.Trim();
            if (string.IsNullOrEmpty(reason) || reason.Length < 5)
            {
                TempData["ApvErr"] = "Vui lòng nhập lý do từ chối (tối thiểu 5 ký tự) để giáo viên biết cần bổ sung gì.";
                return RedirectToAction("Detail", new { id });
            }

            reg.Status = RegStatus.Rejected;
            reg.RejectReason = reason.Length > 500 ? reason.Substring(0, 500) : reason;
            reg.ReviewedDate = DateTime.Now;
            reg.ReviewedBy = Functions.AdminUserName;

            var user = _context.TeacherUsers.Find(reg.TeacherUserID);
            if (user != null) user.IsActive = false;       // vẫn không cho đăng nhập
            _context.SaveChanges();

            TempData["ApvMsg"] = "Đã từ chối yêu cầu của \"" + reg.FullName + "\".";
            return RedirectToAction("Index", new { status = "pending" });
        }
    }
}
