using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace aznews.Controllers
{
    /// <summary>
    /// Gợi ý tìm kiếm cho ô tìm kiếm trên trang giáo viên.
    /// Chỉ trả về lớp và học sinh thuộc các lớp mà giáo viên đang đăng nhập có tiết dạy (tblTimetable).
    /// Không xác định được giáo viên thì không trả dữ liệu nào.
    /// </summary>
    public class TeacherSearchController : Controller
    {
        private readonly string _cs;

        public TeacherSearchController(IConfiguration config)
        {
            _cs = config.GetConnectionString("DefaultConnection")
                  ?? config.GetSection("ConnectionStrings").GetChildren()
                           .Select(c => c.Value).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))
                  ?? throw new InvalidOperationException("Không tìm thấy ConnectionStrings trong appsettings.json");
        }

        private class ClassHit
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Year { get; set; } = string.Empty;
        }

        private class StudentHit
        {
            public int Id { get; set; }
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public int ClassId { get; set; }
        }

        // GET /api/teacher-search?q=nguyen
        [HttpGet("api/teacher-search")]
        public async Task<IActionResult> Search(string? q, CancellationToken ct)
        {
            q = (q ?? string.Empty).Trim();
            if (q.Length > 50) q = q.Substring(0, 50);
            if (q.Length < 2) return Json(Reply(true, null, null, null, new object[0], new object[0]));

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);

            // 1. Xác định giáo viên đang đăng nhập
            var teacher = await ResolveTeacherAsync(conn, ct);
            if (teacher == null)
                return Json(Reply(false, "Không xác định được giáo viên đang đăng nhập.", null, null, new object[0], new object[0]));

            // Học kỳ hiện tại (trang Bảng điểm cần classId + semesterId)
            var semesters = await QueryAsync(conn, ct,
                "SELECT TOP 1 SemesterID FROM tblSemester ORDER BY IsCurrent DESC, StartDate DESC",
                r => Int(r, 0));
            int? semesterId = semesters.Count > 0 ? semesters[0] : (int?)null;

            // 2. Các lớp giáo viên có tiết dạy
            var myClasses = await QueryAsync(conn, ct,
                @"SELECT DISTINCT c.ID, c.ClassName, c.SchoolYear
FROM tblTimetable t
                  JOIN tblSchoolGradeClass c ON c.ID = t.ClassID
                  WHERE t.TeacherUserID = @t
                  ORDER BY c.ClassName",
                r => new ClassHit { Id = Int(r, 0), Name = Str(r, 1), Year = Str(r, 2) },
                new SqlParameter("@t", teacher.Value.UserId));

            if (myClasses.Count == 0)
                return Json(Reply(true, "Bạn chưa có lớp nào trong thời khóa biểu.", teacher.Value.Name, semesterId, new object[0], new object[0]));

            string nq = Fold(q);

            // 3. Lớp khớp từ khóa
            var classHits = myClasses
                .Where(c => Fold(c.Name).Contains(nq))
                .Take(5)
                .Select(c => new { id = c.Id, name = c.Name, year = c.Year })
                .ToList();

            // 4. Học sinh của các lớp đó (lọc bỏ dấu trong bộ nhớ nên gõ "nguyen" vẫn ra "Nguyễn")
            string? classCol = await FindStudentClassColumnAsync(conn, ct);
            if (classCol == null)
                return Json(Reply(true, "Không tìm thấy cột lớp trong bảng tblStudent.", teacher.Value.Name, semesterId, classHits, new object[0]));

            string idList = string.Join(",", myClasses.Select(c => c.Id));   // số nguyên lấy từ CSDL
            var students = await QueryAsync(conn, ct,
                $"SELECT StudentID, StudentCode, FullName, [{classCol}] FROM tblStudent WHERE [{classCol}] IN ({idList})",
                r => new StudentHit { Id = Int(r, 0), Code = Str(r, 1), Name = Str(r, 2), ClassId = Int(r, 3) });

            var classNames = myClasses.ToDictionary(c => c.Id, c => c.Name);
            var studentHits = students
                .Where(s => Fold(s.Name).Contains(nq) || Fold(s.Code).Contains(nq))
                .OrderBy(s => Fold(s.Name).StartsWith(nq) || Fold(s.Code).StartsWith(nq) ? 0 : 1)
                .ThenBy(s => s.Name)
                .Take(8)
                .Select(s => new
                {
                    id = s.Id,
                    code = s.Code,
                    name = s.Name,
                    classId = s.ClassId,
                    className = classNames.TryGetValue(s.ClassId, out var cn) ? cn : string.Empty
                })
                .ToList();

            return Json(Reply(true, null, teacher.Value.Name, semesterId, classHits, studentHits));
        }

        // Đường dẫn cũ /Teacher/Score?classId=... (còn hiện ra khi trình duyệt giữ bản JS cũ)
        // -> tự chuyển sang trang Bảng điểm tổng hợp của học kỳ hiện tại.
        [HttpGet("Teacher/Score")]
        public async Task<IActionResult> OldScoreLink(int? classId, CancellationToken ct)
        {
            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);

            var sem = await QueryAsync(conn, ct,
                "SELECT TOP 1 SemesterID FROM tblSemester ORDER BY IsCurrent DESC, StartDate DESC",
r => Int(r, 0));

            string url = "/Score/Summary?";
            if (classId.HasValue) url += "classId=" + classId.Value + "&";
            if (sem.Count > 0) url += "semesterId=" + sem[0];
            return Redirect(url.TrimEnd('&', '?'));
        }

        // ================= Xác định giáo viên =================

        // Thử lần lượt các giá trị có thể là TeacherUserID trong Session và Claims,
        // giá trị nào có trong bảng tblTeacher thì nhận.
        private async Task<(int UserId, string Name)?> ResolveTeacherAsync(SqlConnection conn, CancellationToken ct)
        {
            var ranked = new List<(int Rank, int Id)>();
            var names = new List<string>();

            void AddId(int rank, int v)
            {
                if (v > 0 && !ranked.Any(x => x.Id == v)) ranked.Add((rank, v));
            }
            void AddText(int rank, string? s)
            {
                if (string.IsNullOrWhiteSpace(s)) return;
                if (int.TryParse(s, out var n)) AddId(rank, n);
                else if (!names.Contains(s)) names.Add(s);
            }

            // ----- Session -----
            try
            {
                var session = HttpContext.Session;
                foreach (var key in session.Keys)
                {
                    if (Regex.IsMatch(key, "role|type|level|count|page|status|semester|year|class|subject", RegexOptions.IgnoreCase))
                        continue;

                    int rank;
                    if (Regex.IsMatch(key, "teacher", RegexOptions.IgnoreCase)) rank = 0;
                    else if (Regex.IsMatch(key, "user", RegexOptions.IgnoreCase)) rank = 2;
                    else if (Regex.IsMatch(key, "(^|[^a-z])id$|^id", RegexOptions.IgnoreCase)) rank = 3;
                    else continue;

                    if (!session.TryGetValue(key, out var bytes) || bytes == null) continue;

                    // Session.SetString lưu UTF-8, Session.SetInt32 lưu 4 byte big-endian
                    string text = Encoding.UTF8.GetString(bytes);
                    if (int.TryParse(text, out var asNumber)) AddId(rank, asNumber);
                    else if (bytes.Length == 4)
                        AddId(rank, (bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3]);
                    else if (!text.Any(char.IsControl)) AddText(rank, text);
                }
            }
            catch (InvalidOperationException)
            {
                // ứng dụng không bật Session: bỏ qua
            }

            // ----- Claims -----
            foreach (var c in User.Claims)
            {
                if (c.Type == ClaimTypes.NameIdentifier) AddText(1, c.Value);
                else if (Regex.IsMatch(c.Type, "teacher", RegexOptions.IgnoreCase)) AddText(0, c.Value);
            }
            AddText(4, User.Identity?.Name);

            foreach (var cand in ranked.OrderBy(x => x.Rank))
            {
var found = await QueryAsync(conn, ct,
                    "SELECT FullName FROM tblTeacher WHERE TeacherUserID = @id",
                    r => Str(r, 0), new SqlParameter("@id", cand.Id));
                if (found.Count > 0) return (cand.Id, found[0]);
            }

            foreach (var n in names)
            {
                var found = await QueryAsync(conn, ct,
                    @"SELECT t.TeacherUserID, t.FullName
                      FROM TeacherUser u JOIN tblTeacher t ON t.TeacherUserID = u.TeacherUserID
                      WHERE u.TeacherUserName = @n OR u.Email = @n",
                    r => (Id: Int(r, 0), Name: Str(r, 1)), new SqlParameter("@n", n));
                if (found.Count > 0) return (found[0].Id, found[0].Name);
            }

            return null;
        }

        // Tên cột nối học sinh với lớp trong tblStudent (thường là ClassID)
        private static async Task<string?> FindStudentClassColumnAsync(SqlConnection conn, CancellationToken ct)
        {
            var cols = await QueryAsync(conn, ct,
                @"SELECT TOP 1 COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
                  WHERE TABLE_NAME = 'tblStudent' AND COLUMN_NAME LIKE '%Class%'
                  ORDER BY CASE WHEN COLUMN_NAME = 'ClassID' THEN 0 ELSE 1 END",
                r => Str(r, 0));
            var col = cols.FirstOrDefault();
            return col != null && Regex.IsMatch(col, "^[A-Za-z0-9_]+$") ? col : null;
        }

        // ================= Hàm phụ =================

        private static object Reply(bool ok, string? message, string? teacher, int? semesterId, IEnumerable<object> classes, IEnumerable<object> students)
            => new { ok, message, teacher, semesterId, classes, students };

        // Bỏ dấu tiếng Việt và chữ hoa để so sánh: "Nguyễn Đức" -> "nguyen duc"
        private static string Fold(string? s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            var d = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (var ch in d)
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return sb.ToString().Normalize(NormalizationForm.FormC)
                     .Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();
        }

        private static async Task<List<T>> QueryAsync<T>(SqlConnection conn, CancellationToken ct, string sql,
            Func<SqlDataReader, T> map, params SqlParameter[] ps)
        {
            var list = new List<T>();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddRange(ps);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) list.Add(map(r));
            return list;
        }

        private static int Int(SqlDataReader r, int i) => r.IsDBNull(i) ? 0 : Convert.ToInt32(r[i]);
private static string Str(SqlDataReader r, int i) => r.IsDBNull(i) ? string.Empty : Convert.ToString(r[i]) ?? string.Empty;
    }
}