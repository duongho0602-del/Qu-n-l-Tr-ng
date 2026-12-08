using System.Text.RegularExpressions;

namespace aznews.Helpers
{
    /// <summary>
    /// Quy đổi "năm học + học kỳ" sang khoảng ngày.
    /// Nếu trường bạn chia kỳ khác, chỉ cần sửa 3 mốc tháng bên dưới.
    ///   Học kỳ 1  : 01/09 -> hết 31/01 năm sau
    ///   Học kỳ 2  : 01/02 -> hết 30/06
    ///   Học kỳ hè : 01/07 -> hết 31/08
    /// (điều kiện: Semester1StartMonth > SummerStartMonth > Semester2StartMonth > 1)
    /// </summary>
    public static class AcademicCalendar
    {
        public const int Semester1StartMonth = 9;
        public const int Semester2StartMonth = 2;
        public const int SummerStartMonth = 7;

        // 0 = cả năm học
        public static readonly Dictionary<int, string> SemesterNames = new()
        {
            { 0, "Cả năm học" },
            { 1, "Học kỳ 1" },
            { 2, "Học kỳ 2" },
            { 3, "Học kỳ hè" }
        };

        public static string Label(int startYear) => $"{startYear}-{startYear + 1}";

        /// <summary>Năm bắt đầu của năm học chứa ngày d (ví dụ 15/03/2026 -> 2025).</summary>
        public static int StartYearOf(DateTime d) =>
            d.Month >= Semester1StartMonth ? d.Year : d.Year - 1;

        /// <summary>Học kỳ (1, 2, 3) của ngày d.</summary>
        public static int SemesterOf(DateTime d)
        {
            if (d.Month >= Semester1StartMonth || d.Month < Semester2StartMonth) return 1;
            if (d.Month < SummerStartMonth) return 2;
            return 3;
        }

        /// <summary>Đọc chuỗi "2025-2026" -> 2025. Sai định dạng thì trả về false.</summary>
        public static bool TryParseSchoolYear(string? text, out int startYear)
        {
            startYear = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;

            var m = Regex.Match(text.Trim(), @"^(\d{4})\s*-\s*(\d{4})$");
            if (!m.Success) return false;

            int a = int.Parse(m.Groups[1].Value);
            int b = int.Parse(m.Groups[2].Value);
            if (b != a + 1 || a < 2000 || a > 2100) return false;

            startYear = a;
            return true;
        }

        /// <summary>Khoảng ngày [from, toExclusive) của một học kỳ (0 = cả năm học).</summary>
        public static (DateTime From, DateTime ToExclusive) GetRange(int startYear, int semester)
        {
            return semester switch
            {
                1 => (new DateTime(startYear, Semester1StartMonth, 1),
                      new DateTime(startYear + 1, Semester2StartMonth, 1)),
                2 => (new DateTime(startYear + 1, Semester2StartMonth, 1),
                      new DateTime(startYear + 1, SummerStartMonth, 1)),
                3 => (new DateTime(startYear + 1, SummerStartMonth, 1),
                      new DateTime(startYear + 1, Semester1StartMonth, 1)),
                _ => (new DateTime(startYear, Semester1StartMonth, 1),
                      new DateTime(startYear + 1, Semester1StartMonth, 1)),
            };
        }
    }
}