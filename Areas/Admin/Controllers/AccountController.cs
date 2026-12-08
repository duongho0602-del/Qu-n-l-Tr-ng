using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly DataContext _context;
        public AccountController(DataContext context)
        {
            _context = context;
        }

        private static string NormRole(string? r) =>
            string.Equals(r, "teacher", StringComparison.OrdinalIgnoreCase) ? "teacher" : "student";

        // ===================== DANH SÁCH + THỐNG KÊ =====================
        public IActionResult Index(string? role, string? q, string? status, int page = 1)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var vm = new AccountIndexViewModel
            {
                Role = NormRole(role),
                Q = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
                Status = string.IsNullOrEmpty(status) ? "all" : status
            };

            // Số liệu tổng hợp (IsActive = false là bị khóa; null coi như đang hoạt động)
            vm.TeacherTotal = _context.TeacherUsers.Count();
            vm.TeacherLocked = _context.TeacherUsers.Count(u => u.IsActive == false);
            vm.TeacherNoProfile = _context.TeacherUsers
                .Count(u => !_context.Teachers.Any(t => t.TeacherUserID == u.TeacherUserID));
            vm.StudentTotal = _context.StudentUsers.Count();
            vm.StudentLocked = _context.StudentUsers.Count(u => u.IsActive == false);
            vm.StudentNoProfile = _context.StudentUsers
                .Count(u => !_context.Students.Any(s => s.StudentUserID == u.StudentUserID));
            vm.AdminTotal = _context.AdminUsers.Count();
            try { vm.TeacherPending = _context.TeacherRegistrations.Count(r => r.Status == RegStatus.Pending); }
            catch (Exception) { vm.TeacherPending = 0; }
            try { vm.StudentPending = _context.StudentRegistrations.Count(r => r.Status == RegStatus.Pending); }
            catch (Exception) { vm.StudentPending = 0; }

            if (vm.Role == "teacher") BuildTeacherRows(vm, page);
            else BuildStudentRows(vm, page);

            return View(vm);
        }

        private void BuildStudentRows(AccountIndexViewModel vm, int page)
        {
            var qry = _context.StudentUsers.AsQueryable();
            if (vm.Q != null)
            {
                var k = vm.Q;
                qry = qry.Where(u => (u.StudentUserName ?? "").Contains(k) || (u.Email ?? "").Contains(k));
            }
            if (vm.Status == "active") qry = qry.Where(u => u.IsActive != false);
            else if (vm.Status == "locked") qry = qry.Where(u => u.IsActive == false);
            else if (vm.Status == "noprofile")
                qry = qry.Where(u => !_context.Students.Any(s => s.StudentUserID == u.StudentUserID));

            vm.TotalRows = qry.Count();
            vm.Page = Math.Max(1, Math.Min(page, vm.TotalPages));
            var users = qry.OrderBy(u => u.StudentUserName)
                           .Skip((vm.Page - 1) * AccountIndexViewModel.PageSize)
                           .Take(AccountIndexViewModel.PageSize).ToList();

            var ids = users.Select(u => u.StudentUserID).ToList();
            var profiles = _context.Students
                .Where(s => s.StudentUserID != null && ids.Contains(s.StudentUserID.Value))
                .Include(s => s.SchoolGradeClass).ToList()
                .GroupBy(s => s.StudentUserID!.Value).ToDictionary(g => g.Key, g => g.First());
            var classes = _context.SchoolGradeClasses.ToDictionary(c => c.ID, c => c.ClassName ?? "");

            foreach (var u in users)
            {
                profiles.TryGetValue(u.StudentUserID, out var p);
                string className = p?.SchoolGradeClass?.ClassName ?? "";
                if (className == "" && u.ClassID.HasValue && classes.TryGetValue(u.ClassID.Value, out var cn))
                    className = cn;
                vm.Rows.Add(new AccountRow
                {
                    Id = u.StudentUserID,
                    UserName = u.StudentUserName ?? "",
                    Email = u.Email ?? "",
                    IsActive = u.IsActive != false,
                    HasProfile = p != null,
                    ProfileName = p?.FullName ?? "",
                    ProfileCode = p?.StudentCode ?? "",
                    ClassName = className
                });
            }
        }

        private void BuildTeacherRows(AccountIndexViewModel vm, int page)
        {
            var qry = _context.TeacherUsers.AsQueryable();
            if (vm.Q != null)
            {
                var k = vm.Q;
                qry = qry.Where(u => (u.TeacherUserName ?? "").Contains(k) || (u.Email ?? "").Contains(k));
            }
            if (vm.Status == "active") qry = qry.Where(u => u.IsActive != false);
            else if (vm.Status == "locked") qry = qry.Where(u => u.IsActive == false);
            else if (vm.Status == "noprofile")
                qry = qry.Where(u => !_context.Teachers.Any(t => t.TeacherUserID == u.TeacherUserID));
            else if (vm.Status == "pending")
                qry = qry.Where(u => _context.TeacherRegistrations.Any(r => r.TeacherUserID == u.TeacherUserID && r.Status == RegStatus.Pending));

            vm.TotalRows = qry.Count();
            vm.Page = Math.Max(1, Math.Min(page, vm.TotalPages));
            var users = qry.OrderBy(u => u.TeacherUserName)
                           .Skip((vm.Page - 1) * AccountIndexViewModel.PageSize)
                           .Take(AccountIndexViewModel.PageSize).ToList();

            var ids = users.Select(u => u.TeacherUserID).ToList();
            var profiles = _context.Teachers
                .Where(t => t.TeacherUserID != null && ids.Contains(t.TeacherUserID.Value)).ToList()
                .GroupBy(t => t.TeacherUserID!.Value).ToDictionary(g => g.Key, g => g.First());
            var lessonCount = TimetableCounts(ids);
            var regs = LatestRegistrations(ids);

            foreach (var u in users)
            {
                profiles.TryGetValue(u.TeacherUserID, out var p);
                vm.Rows.Add(new AccountRow
                {
                    Id = u.TeacherUserID,
                    UserName = u.TeacherUserName ?? "",
                    Email = u.Email ?? "",
                    IsActive = u.IsActive != false,
                    HasProfile = p != null,
                    ProfileName = p?.FullName ?? "",
                    ProfileCode = p?.TeacherCode ?? "",
                    TimetableCount = lessonCount.TryGetValue(u.TeacherUserID, out var n) ? n : 0,
                    RegStatus = regs.TryGetValue(u.TeacherUserID, out var rg) ? rg.Status : "",
                    RegId = regs.TryGetValue(u.TeacherUserID, out var rg2) ? rg2.RegistrationID : 0
                });
            }
        }

        // Yêu cầu đăng ký mới nhất của từng tài khoản giáo viên (bảng chưa có/lỗi -> rỗng)
        private Dictionary<int, TeacherRegistration> LatestRegistrations(List<int> userIds)
        {
            try
            {
                return _context.TeacherRegistrations.Where(r => userIds.Contains(r.TeacherUserID)).ToList()
                    .GroupBy(r => r.TeacherUserID)
                    .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.SubmittedDate).First());
            }
            catch (Exception) { return new Dictionary<int, TeacherRegistration>(); }
        }

        // Tài khoản giáo viên chưa được duyệt (chờ duyệt / bị từ chối) thì không được mở khóa ở đây
        private bool NeedsApproval(int teacherUserId)
        {
            var d = LatestRegistrations(new List<int> { teacherUserId });
            return d.TryGetValue(teacherUserId, out var r) && r.Status != RegStatus.Approved;
        }

        private List<TeacherRegistration> RegistrationsOf(int teacherUserId)
        {
            try { return _context.TeacherRegistrations.Where(r => r.TeacherUserID == teacherUserId).ToList(); }
            catch (Exception) { return new List<TeacherRegistration>(); }
        }

        // Tài khoản học sinh chưa được duyệt (chờ duyệt / bị từ chối) thì không được mở khóa ở đây
        private bool StudentNeedsApproval(int studentUserId)
        {
            try
            {
                var r = _context.StudentRegistrations.Where(x => x.StudentUserID == studentUserId)
                    .OrderByDescending(x => x.SubmittedDate).FirstOrDefault();
                return r != null && r.Status != RegStatus.Approved;
            }
            catch (Exception) { return false; }
        }

        private List<StudentRegistration> StudentRegistrationsOf(int studentUserId)
        {
            try { return _context.StudentRegistrations.Where(r => r.StudentUserID == studentUserId).ToList(); }
            catch (Exception) { return new List<StudentRegistration>(); }
        }

        // Số tiết trong thời khóa biểu của từng giáo viên (lỗi bảng -> coi như 0)
        private Dictionary<int, int> TimetableCounts(List<int> teacherUserIds)
        {
            try
            {
                return _context.Timetables
                    .Where(t => t.IsActive == true && teacherUserIds.Contains(t.TeacherUserID))
                    .GroupBy(t => t.TeacherUserID)
                    .Select(g => new { g.Key, N = g.Count() })
                    .ToDictionary(x => x.Key, x => x.N);
            }
            catch (Exception) { return new Dictionary<int, int>(); }
        }

        // ===================== SỬA =====================
        public IActionResult Edit(string? role, int? id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");
            if (id == null || id == 0) return NotFound();

            var vm = LoadEdit(NormRole(role), id.Value);
            if (vm == null) return NotFound();
            return View(vm);
        }

        private AccountEditViewModel? LoadEdit(string role, int id)
        {
            var vm = new AccountEditViewModel { Role = role, Id = id };
            if (role == "teacher")
            {
                var u = _context.TeacherUsers.Find(id);
                if (u == null) return null;
                vm.UserName = u.TeacherUserName;
                vm.Email = u.Email;
                vm.IsActive = u.IsActive != false;
                RefreshProfileInfo(vm);
            }
            else
            {
                var u = _context.StudentUsers.Find(id);
                if (u == null) return null;
                vm.UserName = u.StudentUserName;
                vm.Email = u.Email;
                vm.IsActive = u.IsActive != false;
                var p = _context.Students.FirstOrDefault(s => s.StudentUserID == id);
                vm.ClassID = u.ClassID ?? p?.ClassID;
                RefreshProfileInfo(vm);
            }
            FillClasses(vm);
            return vm;
        }

        private void RefreshProfileInfo(AccountEditViewModel vm)
        {
            if (vm.Role == "teacher")
            {
                var p = _context.Teachers.FirstOrDefault(t => t.TeacherUserID == vm.Id);
                vm.ProfileInfo = p == null ? "" : $"{p.FullName} ({p.TeacherCode})";
                vm.LockedByApproval = NeedsApproval(vm.Id);
                if (vm.LockedByApproval) vm.IsActive = false;
            }
            else
            {
                var p = _context.Students.FirstOrDefault(s => s.StudentUserID == vm.Id);
                vm.ProfileInfo = p == null ? "" : $"{p.FullName} ({p.StudentCode})";
                vm.LockedByApproval = StudentNeedsApproval(vm.Id);
                if (vm.LockedByApproval) vm.IsActive = false;
            }
        }

        private void FillClasses(AccountEditViewModel vm)
        {
            vm.Classes = _context.SchoolGradeClasses.Where(c => c.IsActive)
                .OrderBy(c => c.ClassName)
                .Select(c => new SelectListItem { Value = c.ID.ToString(), Text = (c.ClassName ?? "") + " - " + (c.SchoolYear ?? "") })
                .ToList();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(AccountEditViewModel vm)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            vm.Role = NormRole(vm.Role);
            vm.UserName = vm.UserName?.Trim();
            vm.Email = string.IsNullOrWhiteSpace(vm.Email) ? null : vm.Email.Trim();

            // Tên đăng nhập không được trùng với tài khoản khác
            if (ModelState.IsValid && !string.IsNullOrEmpty(vm.UserName))
            {
                bool dup = vm.Role == "teacher"
                    ? _context.TeacherUsers.Any(x => x.TeacherUserName == vm.UserName && x.TeacherUserID != vm.Id)
                    : _context.StudentUsers.Any(x => x.StudentUserName == vm.UserName && x.StudentUserID != vm.Id);
                if (dup) ModelState.AddModelError(nameof(vm.UserName), "Tên đăng nhập đã tồn tại");
            }

            if (!ModelState.IsValid)
            {
                RefreshProfileInfo(vm);
                FillClasses(vm);
                return View(vm);
            }

            if (vm.Role == "teacher")
            {
                var u = _context.TeacherUsers.Find(vm.Id);
                if (u == null) return NotFound();
                u.TeacherUserName = vm.UserName;
                u.Email = vm.Email;
                u.IsActive = NeedsApproval(vm.Id) ? false : vm.IsActive;   // chưa duyệt hồ sơ thì giữ nguyên trạng thái khóa
                if (!string.IsNullOrEmpty(vm.NewPassword)) u.Password = Functions.MD5Password(vm.NewPassword);
            }
            else
            {
                var u = _context.StudentUsers.Find(vm.Id);
                if (u == null) return NotFound();
                u.StudentUserName = vm.UserName;
                u.Email = vm.Email;
                u.IsActive = StudentNeedsApproval(vm.Id) ? false : vm.IsActive;   // chưa duyệt hồ sơ thì giữ nguyên trạng thái khóa
                u.ClassID = vm.ClassID;
                if (!string.IsNullOrEmpty(vm.NewPassword)) u.Password = Functions.MD5Password(vm.NewPassword);

                // Đồng bộ lớp sang hồ sơ học sinh (nếu đã liên kết)
                var p = _context.Students.FirstOrDefault(s => s.StudentUserID == vm.Id);
                if (p != null && p.ClassID != vm.ClassID) p.ClassID = vm.ClassID;
            }

            _context.SaveChanges();
            TempData["AccMsg"] = "Đã cập nhật tài khoản \"" + vm.UserName + "\"" +
                                 (string.IsNullOrEmpty(vm.NewPassword) ? "." : " và đặt lại mật khẩu.");
            return RedirectToAction("Index", new { role = vm.Role });
        }

        // ===================== KHÓA / MỞ KHÓA NHANH =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleActive(string? role, int id, string? q, string? status, int page = 1)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            role = NormRole(role);
            bool nowActive;
            if (role == "teacher")
            {
                var u = _context.TeacherUsers.Find(id);
                if (u == null) return NotFound();
                if (NeedsApproval(id))
                {
                    TempData["AccErr"] = "Tài khoản này chưa được duyệt hồ sơ. Hãy xử lý tại mục Duyệt tài khoản GV.";
                    return RedirectToAction("Index", new { role, q, status, page });
                }
                u.IsActive = u.IsActive == false;     // đang khóa -> mở, còn lại -> khóa
                nowActive = u.IsActive == true;
            }
            else
            {
                var u = _context.StudentUsers.Find(id);
                if (u == null) return NotFound();
                if (StudentNeedsApproval(id))
                {
                    TempData["AccErr"] = "Tài khoản này chưa được duyệt hồ sơ. Hãy xử lý tại mục Duyệt tài khoản HS.";
                    return RedirectToAction("Index", new { role, q, status, page });
                }
                u.IsActive = u.IsActive == false;
                nowActive = u.IsActive == true;
            }
            _context.SaveChanges();
            TempData["AccMsg"] = nowActive ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản. Người dùng sẽ không đăng nhập được nữa.";
            return RedirectToAction("Index", new { role, q, status, page });
        }

        // ===================== XÓA =====================
        public IActionResult Delete(string? role, int? id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");
            if (id == null || id == 0) return NotFound();

            var vm = BuildDelete(NormRole(role), id.Value);
            if (vm == null) return NotFound();
            return View(vm);
        }

        private AccountDeleteViewModel? BuildDelete(string role, int id)
        {
            var vm = new AccountDeleteViewModel { Role = role, Id = id };
            if (role == "teacher")
            {
                var u = _context.TeacherUsers.Find(id);
                if (u == null) return null;
                vm.UserName = u.TeacherUserName ?? "";
                vm.Email = u.Email ?? "";

                int lessons = TimetableCounts(new List<int> { id }).TryGetValue(id, out var n) ? n : 0;
                if (lessons > 0)
                {
                    vm.CanDelete = false;
                    vm.BlockReason = "Giáo viên này đang có " + lessons + " tiết trong thời khóa biểu. " +
                                     "Hãy chuyển các tiết sang giáo viên khác trước, hoặc chỉ khóa tài khoản.";
                }
                var p = _context.Teachers.FirstOrDefault(t => t.TeacherUserID == id);
                if (p != null)
                {
                    vm.ProfileInfo = $"{p.FullName} ({p.TeacherCode})";
                    vm.Notes.Add("Hồ sơ giáo viên vẫn được giữ lại, chỉ bỏ liên kết với tài khoản này.");
                }
            }
            else
            {
                var u = _context.StudentUsers.Find(id);
                if (u == null) return null;
                vm.UserName = u.StudentUserName ?? "";
                vm.Email = u.Email ?? "";

                var p = _context.Students.FirstOrDefault(s => s.StudentUserID == id);
                if (p != null)
                {
                    vm.ProfileInfo = $"{p.FullName} ({p.StudentCode})";
                    int scores = _context.Scores.Count(s => s.StudentID == p.StudentID);
                    vm.Notes.Add("Hồ sơ học sinh" + (scores > 0 ? " cùng " + scores + " đầu điểm" : "") +
                                 " vẫn được giữ lại, chỉ bỏ liên kết với tài khoản này.");
                }
            }
            vm.Notes.Add("Sau khi xóa, người dùng không thể đăng nhập bằng tài khoản này nữa. Thao tác không thể hoàn tác.");
            return vm;
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(string? role, int id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            role = NormRole(role);
            var info = BuildDelete(role, id);
            if (info == null) return NotFound();
            if (!info.CanDelete)
            {
                TempData["AccErr"] = info.BlockReason;
                return RedirectToAction("Index", new { role });
            }

            try
            {
                using var tx = _context.Database.BeginTransaction();
                if (role == "teacher")
                {
                    // Bỏ liên kết hồ sơ trước để không vướng khóa ngoại
                    foreach (var p in _context.Teachers.Where(t => t.TeacherUserID == id).ToList())
                        p.TeacherUserID = null;
                    _context.SaveChanges();

                    foreach (var rg in RegistrationsOf(id)) _context.TeacherRegistrations.Remove(rg);

                    var u = _context.TeacherUsers.Find(id);
                    if (u != null) _context.TeacherUsers.Remove(u);
                }
                else
                {
                    foreach (var p in _context.Students.Where(s => s.StudentUserID == id).ToList())
                        p.StudentUserID = null;
                    _context.SaveChanges();

                    foreach (var rg in StudentRegistrationsOf(id)) _context.StudentRegistrations.Remove(rg);

                    var u = _context.StudentUsers.Find(id);
                    if (u != null) _context.StudentUsers.Remove(u);
                }
                _context.SaveChanges();
                tx.Commit();
                TempData["AccMsg"] = "Đã xóa tài khoản \"" + info.UserName + "\".";
            }
            catch (DbUpdateException)
            {
                TempData["AccErr"] = "Không thể xóa tài khoản \"" + info.UserName +
                                     "\" vì còn dữ liệu liên quan. Hãy khóa tài khoản thay vì xóa.";
            }
            return RedirectToAction("Index", new { role });
        }
    }
}
