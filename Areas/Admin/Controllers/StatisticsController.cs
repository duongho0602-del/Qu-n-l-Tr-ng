using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using aznews.Models;
// DataContext nằm trong aznews.Models (đã using ở trên). Nếu báo lỗi CS0246 thì thêm using đúng namespace của DataContext.

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    // ĐỔI: nếu các controller Admin khác có [Authorize] hoặc filter kiểm tra đăng nhập,
    // hãy chép đúng dòng đó vào đây để trang này chỉ dành cho admin.
    public class StatisticsController : Controller
    {
        // Tên DbContext lấy từ LoginController.cs
        private readonly DataContext _context;

        public StatisticsController(DataContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var vm = new StatisticsViewModel();

            await _context.Database.OpenConnectionAsync();
            try
            {
                var conn = _context.Database.GetDbConnection();

                // Con người
                vm.Students = await CountAsync(conn, "tblStudent", vm);

                // Học vụ
                vm.Classes = await CountAsync(conn, "tblSchoolGradeClass", vm);
                vm.Subjects = await CountAsync(conn, "tblSubject", vm);
                vm.Semesters = await CountAsync(conn, "tblSemester", vm);
                vm.Scores = await CountAsync(conn, "tblScore", vm);
                vm.AttendanceRecords = await CountAsync(conn, "tblAttendance", vm);

                // Tài khoản đăng nhập
                vm.AdminAccounts = await CountAsync(conn, "AdminUser", vm);
                vm.StudentAccounts = await CountAsync(conn, "StudentUser", vm);
                vm.TeacherAccounts = await CountAsync(conn, "TeacherUser", vm);
                // Số giáo viên ở mục "Con người" đếm theo tài khoản, nên thêm tài khoản là số này tăng
                vm.Teachers = vm.TeacherAccounts;

                // Thông báo
                vm.Notifications = await CountAsync(conn, "tblNotification", vm);
                vm.RecentNotifications = await GetRecentNotificationsAsync(conn, vm);
            }
            finally
            {
                await _context.Database.CloseConnectionAsync();
            }

            return View(vm);
        }

        // Tên bảng là hằng số trong code (không nhận từ người dùng) nên an toàn với SQL injection.
        private static async Task<int> CountAsync(DbConnection conn, string table, StatisticsViewModel vm)
        {
            try
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = $"SELECT COUNT(*) FROM [dbo].[{table}]";
                var result = await cmd.ExecuteScalarAsync();
                return Convert.ToInt32(result);
            }
            catch (Exception ex)
            {
                vm.Errors.Add($"{table}: {ex.Message}");
                return 0;
            }
        }

        private static async Task<List<RecentNotificationItem>> GetRecentNotificationsAsync(
            DbConnection conn, StatisticsViewModel vm)
        {
            var list = new List<RecentNotificationItem>();
            try
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText =
                    "SELECT TOP 5 Title, CreatedDate FROM [dbo].[tblNotification] ORDER BY CreatedDate DESC";

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new RecentNotificationItem
                    {
                        Title = reader.IsDBNull(0) ? "" : reader.GetString(0),
                        CreatedDate = reader.IsDBNull(1) ? DateTime.MinValue : reader.GetDateTime(1)
                    });
                }
            }
            catch (Exception ex)
            {
                vm.Errors.Add($"tblNotification (danh sách gần đây): {ex.Message}");
            }
            return list;
        }
    }
}