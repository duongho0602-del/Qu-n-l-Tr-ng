using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using aznews.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    // TODO: thêm đúng cách kiểm tra đăng nhập mà StatisticsController của bạn đang dùng
    // (ví dụ [Authorize] hoặc kiểm tra Session), để trang này không mở công khai.
    public class ThongKeController : Controller
    {
        private readonly string _cs;

        public ThongKeController(IConfiguration config)
        {
            // Lấy chuỗi kết nối "DefaultConnection"; nếu tên khác thì lấy chuỗi đầu tiên trong ConnectionStrings
            _cs = config.GetConnectionString("DefaultConnection")
                  ?? config.GetSection("ConnectionStrings").GetChildren()
                           .Select(c => c.Value).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))
                  ?? throw new InvalidOperationException("Không tìm thấy ConnectionStrings trong appsettings.json");
        }

        // Ví dụ: /Admin/ThongKe?namHoc=2026-2027&hocKy=1   (bỏ hocKy = xem cả năm học)
        public async Task<IActionResult> Index(string? namHoc, int? hocKy)
        {
            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync();

            // ===== 1. Danh sách học kỳ -> năm học =====
            var semesters = await QueryAsync(conn,
                "SELECT SemesterID, SchoolYear, SemesterName, StartDate, EndDate, IsCurrent " +
                "FROM tblSemester ORDER BY SchoolYear DESC, StartDate",
                r => new ThongKeViewModel.SemesterItem
                {
                    SemesterID = Int(r, 0),
                    SchoolYear = Str(r, 1),
                    SemesterName = Str(r, 2),
                    StartDate = Date(r, 3),
                    EndDate = Date(r, 4),
                    IsCurrent = !r.IsDBNull(5) && Convert.ToBoolean(r[5])
                });

            var years = semesters.Select(s => s.SchoolYear).Distinct().ToList();

            string year = years.FirstOrDefault(y => y == namHoc)
                          ?? semesters.FirstOrDefault(s => s.IsCurrent)?.SchoolYear
                          ?? years.FirstOrDefault()
                          ?? string.Empty;

            var yearSemesters = semesters.Where(s => s.SchoolYear == year).ToList();

            // 0 = cả năm học. Vào trang lần đầu (không có tham số) thì chọn học kỳ hiện tại.
            int semesterId = 0;
            if (hocKy.HasValue)
                semesterId = yearSemesters.Any(s => s.SemesterID == hocKy.Value) ? hocKy.Value : 0;
            else if (string.IsNullOrEmpty(namHoc))
                semesterId = semesters.FirstOrDefault(s => s.IsCurrent)?.SemesterID ?? 0;
            var chosen = yearSemesters.FirstOrDefault(s => s.SemesterID == semesterId);
            var ids = semesterId == 0
                ? yearSemesters.Select(s => s.SemesterID).ToList()
                : new List<int> { semesterId };
            string inList = ids.Any() ? string.Join(",", ids) : "NULL";   // ids là số nguyên lấy từ CSDL nên nối chuỗi an toàn

            var vm = new ThongKeViewModel
            {
                SchoolYears = years,
                SchoolYear = year,
                YearSemesters = yearSemesters,
                SemesterID = semesterId,
                SemesterName = chosen?.SemesterName ?? "Cả năm học"
            };

            if (semesterId == 0 && yearSemesters.Any())
            {
                var startDate = yearSemesters.Where(s => s.StartDate.HasValue).Select(s => s.StartDate!.Value).DefaultIfEmpty().Min();
                var endDate = yearSemesters.Where(s => s.EndDate.HasValue).Select(s => s.EndDate!.Value).DefaultIfEmpty().Max();
                vm.PeriodText = startDate != default && endDate != default ? $"{startDate:dd/MM/yyyy} – {endDate:dd/MM/yyyy}" : string.Empty;
            }
            else if (chosen != null && chosen.StartDate.HasValue && chosen.EndDate.HasValue)
            {
                vm.PeriodText = $"{chosen.StartDate:dd/MM/yyyy} – {chosen.EndDate:dd/MM/yyyy}";
            }

            // ===== 2. Số liệu thẻ =====
            var sum = (await QueryAsync(conn,
                $"SELECT COUNT(DISTINCT StudentID), AVG(AvgScore) FROM vw_SemesterAverage WHERE SemesterID IN ({inList})",
                r => (Students: Int(r, 0), Avg: Dec(r, 1)))).First();
            vm.StudentsWithScore = sum.Students;
            vm.AvgScore = sum.Avg;

            vm.ScoreEntries = Convert.ToInt32(await ScalarAsync(conn,
                $"SELECT COUNT(*) FROM tblScore WHERE SemesterID IN ({inList})") ?? 0);

            // ===== 3. Xếp loại học lực (đếm theo lượt học sinh – học kỳ) =====
            vm.Classifications = await QueryAsync(conn,
                $"SELECT ISNULL(Classification, N'Chưa xếp loại'), COUNT(*) FROM vw_SemesterAverage " +
                $"WHERE SemesterID IN ({inList}) GROUP BY Classification ORDER BY COUNT(*) DESC",
                r => new ThongKeViewModel.LabelCount { Label = Str(r, 0), Count = Int(r, 1) });

            // ===== 4. Phân bố điểm trung bình (thang điểm 10) =====
            var bandCounts = (await QueryAsync(conn,
                $@"SELECT Band, COUNT(*) FROM (
                       SELECT CASE WHEN AvgScore < 5 THEN 0 WHEN AvgScore < 6.5 THEN 1
                                   WHEN AvgScore < 8 THEN 2 WHEN AvgScore < 9 THEN 3 ELSE 4 END AS Band
                       FROM vw_SemesterAverage
                       WHERE SemesterID IN ({inList}) AND AvgScore IS NOT NULL) t
                   GROUP BY Band",
                   r => (Band: Int(r, 0), Count: Int(r, 1)))).ToDictionary(x => x.Band, x => x.Count);

            string[] bandNames = { "Dưới 5,0", "5,0 – dưới 6,5", "6,5 – dưới 8,0", "8,0 – dưới 9,0", "Từ 9,0 trở lên" };
            for (int i = 0; i < bandNames.Length; i++)
                vm.ScoreBands.Add(new ThongKeViewModel.LabelCount
                {
                    Label = bandNames[i],
                    Count = bandCounts.TryGetValue(i, out var c) ? c : 0
                });

            // ===== 5. Điểm trung bình theo môn =====
            var subjectNames = await LoadSubjectNamesAsync(conn);
            vm.Subjects = await QueryAsync(conn,
                $"SELECT SubjectID, AVG(AvgScore), COUNT(DISTINCT StudentID) FROM vw_SubjectAverage " +
                $"WHERE SemesterID IN ({inList}) GROUP BY SubjectID ORDER BY AVG(AvgScore) DESC",
                r =>
                {
                    int id = Int(r, 0);
                    return new ThongKeViewModel.SubjectRow
                    {
                        SubjectID = id,
                        SubjectName = subjectNames.TryGetValue(id, out var n) ? n : $"Môn #{id}",
                        AvgScore = Dec(r, 1),
                        StudentCount = Int(r, 2)
                    };
                });

            // ===== 6. So sánh các học kỳ trong năm học =====
            var perSemester = await QueryAsync(conn,
                $"SELECT SemesterID, COUNT(DISTINCT StudentID), AVG(AvgScore) FROM vw_SemesterAverage " +
                $"WHERE SemesterID IN ({(yearSemesters.Any() ? string.Join(",", yearSemesters.Select(s => s.SemesterID)) : "NULL")}) " +
                $"GROUP BY SemesterID",
                r => (Id: Int(r, 0), Students: Int(r, 1), Avg: Dec(r, 2)));

            foreach (var s in yearSemesters)
            {
                var row = perSemester.FirstOrDefault(x => x.Id == s.SemesterID);
                vm.SemesterCompare.Add(new ThongKeViewModel.SemesterSummary
                {
                    Semester = s,
                    Students = row.Students,
                    AvgScore = row.Avg
                });
            }

            // ===== 7. Lớp của năm học =====
            vm.Classes = await QueryAsync(conn,
                "SELECT SchoolName, GradeName, ClassName, StudentCount, MaleCount, FemaleCount " +
                "FROM vw_ClassStatistics WHERE SchoolYear = @y ORDER BY GradeName, ClassName",
                r => new ThongKeViewModel.ClassRow
                {
                    SchoolName = Str(r, 0),
                    GradeName = Str(r, 1),
                    ClassName = Str(r, 2),
                    StudentCount = Int(r, 3),
                    MaleCount = Int(r, 4),
                    FemaleCount = Int(r, 5)
                },
                new SqlParameter("@y", year));
            vm.ClassCount = vm.Classes.Count;

            return View(vm);
        }
        // ================= Hàm phụ =================

        // Tự tìm bảng môn học (bảng có cột SubjectID và SubjectName, ưu tiên tblSubject).
        // Không tìm được thì trang vẫn chạy, chỉ hiện "Môn #id".
        private static async Task<Dictionary<int, string>> LoadSubjectNamesAsync(SqlConnection conn)
        {
            var names = new Dictionary<int, string>();
            try
            {
                string? table = (await ScalarAsync(conn,
                    @"SELECT TOP 1 c.TABLE_NAME
                      FROM INFORMATION_SCHEMA.COLUMNS c
                      JOIN INFORMATION_SCHEMA.COLUMNS k ON k.TABLE_NAME = c.TABLE_NAME AND k.COLUMN_NAME = 'SubjectID'
                      JOIN INFORMATION_SCHEMA.TABLES t ON t.TABLE_NAME = c.TABLE_NAME AND t.TABLE_TYPE = 'BASE TABLE'
                      WHERE c.COLUMN_NAME = 'SubjectName'
                      ORDER BY CASE WHEN c.TABLE_NAME = 'tblSubject' THEN 0 ELSE 1 END"))?.ToString();

                if (table == null || !Regex.IsMatch(table, "^[A-Za-z0-9_]+$")) return names;

                var rows = await QueryAsync(conn, $"SELECT SubjectID, SubjectName FROM [{table}]",
                    r => (Id: Int(r, 0), Name: Str(r, 1)));
                foreach (var x in rows) names[x.Id] = x.Name;
            }
            catch
            {
                // bỏ qua: dùng nhãn "Môn #id"
            }
            return names;
        }

        private static async Task<List<T>> QueryAsync<T>(SqlConnection conn, string sql,
            Func<SqlDataReader, T> map, params SqlParameter[] ps)
        {
            var list = new List<T>();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddRange(ps);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) list.Add(map(r));
            return list;
        }

        private static async Task<object?> ScalarAsync(SqlConnection conn, string sql)
        {
            await using var cmd = new SqlCommand(sql, conn);
            var v = await cmd.ExecuteScalarAsync();
            return v == DBNull.Value ? null : v;
        }

        private static int Int(SqlDataReader r, int i) => r.IsDBNull(i) ? 0 : Convert.ToInt32(r[i]);
        private static decimal? Dec(SqlDataReader r, int i) => r.IsDBNull(i) ? null : Convert.ToDecimal(r[i]);
        private static string Str(SqlDataReader r, int i) => r.IsDBNull(i) ? string.Empty : Convert.ToString(r[i]) ?? string.Empty;
        private static DateTime? Date(SqlDataReader r, int i) => r.IsDBNull(i) ? null : Convert.ToDateTime(r[i]);
    }
}