using System.Globalization;
using System.Text;
using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class StudentApprovalController : Controller
    {
        private readonly DataContext _context;
        public StudentApprovalController(DataContext context)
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

            var vm = new StuApprovalIndexViewModel { Status = status };
            vm.PendingCount = _context.StudentRegistrations.Count(r => r.Status == RegStatus.Pending);
            vm.ApprovedCount = _context.StudentRegistrations.Count(r => r.Status == RegStatus.Approved);
            vm.RejectedCount = _context.StudentRegistrations.Count(r => r.Status == RegStatus.Rejected);

            var qry = _context.StudentRegistrations.AsQueryable();
            if (status == "pending") qry = qry.Where(r => r.Status == RegStatus.Pending);
            else if (status == "approved") qry = qry.Where(r => r.Status == RegStatus.Approved);
            else if (status == "rejected") qry = qry.Where(r => r.Status == RegStatus.Rejected);

            var list = qry.OrderByDescending(r => r.SubmittedDate).Take(200).ToList();
            var uids = list.Select(r => r.StudentUserID).ToList();
            var users = _context.StudentUsers.Where(u => uids.Contains(u.StudentUserID))
                                .ToDictionary(u => u.StudentUserID);
            var classNames = _context.SchoolGradeClasses.ToList()
                                .GroupBy(c => c.ID).ToDictionary(g => g.Key, g => g.First().ClassName ?? "");

            foreach (var r in list)
            {
                users.TryGetValue(r.StudentUserID, out var u);
                string cn = r.ClassID.HasValue && classNames.TryGetValue(r.ClassID.Value, out var n) ? n : "";
                vm.Rows.Add(new StuApprovalRow
                {
                    RegistrationID = r.RegistrationID,
                    StudentUserID = r.StudentUserID,
                    UserName = u?.StudentUserName ?? "(tài khoản đã bị xóa)",
                    Email = u?.Email ?? "",
                    FullName = r.FullName,
                    Phone = r.Phone ?? "",
                    ClassName = cn,
                    StudentCode = r.StudentCode ?? "",
                    HasLinkedProfile = r.LinkedStudentID.HasValue,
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

        private StuApprovalDetailViewModel? BuildDetail(int id)
        {
            var reg = _context.StudentRegistrations.Find(id);
            if (reg == null) return null;

            var vm = new StuApprovalDetailViewModel { Reg = reg };
            var user = _context.StudentUsers.Find(reg.StudentUserID);
            if (user == null) vm.AccountExists = false;
            else
            {
                vm.UserName = user.StudentUserName ?? "";
                vm.Email = user.Email ?? "";
                vm.AccountActive = user.IsActive != false;
            }

            // Hồ sơ liên kết: theo mã khai báo (LinkedStudentID) hoặc hồ sơ đã gắn với tài khoản (sau khi duyệt)
            tblStudent? profile = reg.LinkedStudentID.HasValue
                ? _context.Students.Find(reg.LinkedStudentID.Value)
                : _context.Students.FirstOrDefault(s => s.StudentUserID == reg.StudentUserID);
            vm.Profile = profile;

            if (profile != null)
            {
                vm.NameMatches = Norm(profile.FullName) == Norm(reg.FullName);
                if (profile.StudentUserID != null && profile.StudentUserID != reg.StudentUserID)
                    vm.ConflictMessage = "Hồ sơ này hiện đã được liên kết với một tài khoản khác nên không thể duyệt liên kết.";
            }
            else if (reg.LinkedStudentID.HasValue)
            {
                vm.ConflictMessage = "Hồ sơ học sinh mà người dùng đã liên kết không còn tồn tại.";
            }

            vm.SuggestedCode = !string.IsNullOrWhiteSpace(reg.StudentCode)
                ? reg.StudentCode!
                : "HS" + reg.StudentUserID.ToString("D4");

            vm.Classes = _context.SchoolGradeClasses.Where(c => c.IsActive)
                .OrderBy(c => c.ClassName)
                .Select(c => new SelectListItem { Value = c.ID.ToString(), Text = (c.ClassName ?? "") + " - " + (c.SchoolYear ?? "") })
                .ToList();
            vm.RegClassName = ClassName(reg.ClassID);
            vm.ProfileClassName = ClassName(profile?.ClassID);
            vm.SelectedClassId = profile?.ClassID ?? reg.ClassID;
            return vm;
        }

        private string ClassName(int? classId)
        {
            if (!classId.HasValue) return "";
            var c = _context.SchoolGradeClasses.FirstOrDefault(x => x.ID == classId.Value);
            return c == null ? "" : (c.ClassName ?? "") + " - " + (c.SchoolYear ?? "");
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
        public IActionResult Approve(int id, string? studentCode, int? classId)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var reg = _context.StudentRegistrations.Find(id);
            if (reg == null) return NotFound();

            IActionResult Fail(string msg)
            {
                TempData["ApvErr"] = msg;
                return RedirectToAction("Detail", new { id });
            }

            if (reg.Status == RegStatus.Approved)
                return Fail("Yêu cầu này đã được duyệt trước đó.");

            var user = _context.StudentUsers.Find(reg.StudentUserID);
            if (user == null) return Fail("Tài khoản học sinh không còn tồn tại.");

            if (classId.HasValue && !_context.SchoolGradeClasses.Any(c => c.ID == classId.Value && c.IsActive))
                return Fail("Lớp được chọn không tồn tại hoặc đã ngưng hoạt động.");

            tblStudent? profile;
            if (reg.LinkedStudentID.HasValue)
            {
                profile = _context.Students.Find(reg.LinkedStudentID.Value);
                if (profile == null)
                    return Fail("Hồ sơ học sinh mà người dùng liên kết không còn tồn tại. Hãy từ chối yêu cầu để họ đăng ký lại.");
                if (profile.StudentUserID != null && profile.StudentUserID != user.StudentUserID)
                    return Fail("Hồ sơ học sinh này đã được liên kết với tài khoản khác.");
                profile.StudentUserID = user.StudentUserID;
                if (classId.HasValue) profile.ClassID = classId;
            }
            else
            {
                profile = _context.Students.FirstOrDefault(s => s.StudentUserID == user.StudentUserID);
                if (profile == null)
                {
                    // Chưa có hồ sơ: tạo mới từ thông tin khai báo
                    string code = (studentCode ?? reg.StudentCode ?? "").Trim();
                    if (code == "") code = "HS" + user.StudentUserID.ToString("D4");
                    if (code.Length > 20) return Fail("Mã học sinh tối đa 20 ký tự.");
                    if (_context.Students.Any(s => s.StudentCode == code))
                        return Fail("Mã học sinh \"" + code + "\" đã tồn tại. Vui lòng nhập mã khác.");

                    profile = new tblStudent
                    {
                        StudentUserID = user.StudentUserID,
                        StudentCode = code,
                        FullName = reg.FullName,
                        Gender = (reg.Gender == "Nam" || reg.Gender == "Nữ" || reg.Gender == "Khác") ? reg.Gender : null,
                        DateOfBirth = reg.DateOfBirth,
                        Phone = reg.Phone,
                        Address = reg.Address,
                        ClassID = classId ?? reg.ClassID,
                        IsActive = true
                    };
                    _context.Students.Add(profile);
                }
                else if (classId.HasValue)
                {
                    profile.ClassID = classId;
                }
            }

            user.IsActive = true;                                  // cấp quyền sử dụng
            user.ClassID = profile.ClassID ?? classId ?? reg.ClassID;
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
                return Fail("Không thể duyệt vì dữ liệu bị trùng hoặc không hợp lệ (ví dụ mã học sinh đã tồn tại).");
            }

            TempData["ApvMsg"] = "Đã duyệt tài khoản \"" + user.StudentUserName + "\". Học sinh có thể đăng nhập ngay.";
            return RedirectToAction("Index", new { status = "pending" });
        }

        // ===================== TỪ CHỐI =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reject(int id, string? reason)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var reg = _context.StudentRegistrations.Find(id);
            if (reg == null) return NotFound();

            if (reg.Status != RegStatus.Pending)
            {
                TempData["ApvErr"] = "Chỉ có thể từ chối yêu cầu đang chờ duyệt.";
                return RedirectToAction("Detail", new { id });
            }
            reason = reason?.Trim();
            if (string.IsNullOrEmpty(reason) || reason.Length < 5)
            {
                TempData["ApvErr"] = "Vui lòng nhập lý do từ chối (tối thiểu 5 ký tự) để học sinh biết cần bổ sung gì.";
                return RedirectToAction("Detail", new { id });
            }

            reg.Status = RegStatus.Rejected;
            reg.RejectReason = reason.Length > 500 ? reason.Substring(0, 500) : reason;
            reg.ReviewedDate = DateTime.Now;
            reg.ReviewedBy = Functions.AdminUserName;

            var user = _context.StudentUsers.Find(reg.StudentUserID);
            if (user != null) user.IsActive = false;               // vẫn không cho đăng nhập
            _context.SaveChanges();

            TempData["ApvMsg"] = "Đã từ chối yêu cầu của \"" + reg.FullName + "\".";
            return RedirectToAction("Index", new { status = "pending" });
        }
    }
}
