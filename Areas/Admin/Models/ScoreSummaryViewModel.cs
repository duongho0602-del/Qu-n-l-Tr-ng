using System.Globalization;

namespace aznews.Models
{
    public static class ScoreHelper
    {
        // Xếp loại giống view vw_SemesterAverage trong database
        public static string Classify(decimal? avg)
        {
            if (avg == null) return "";
            if (avg >= 8.0m) return "Giỏi";
            if (avg >= 6.5m) return "Khá";
            if (avg >= 5.0m) return "Trung bình";
            return "Yếu";
        }

        // Định dạng điểm, không phụ thuộc culture của máy
        public static string Fmt(decimal? v, string format = "0.0#")
        {
            return v.HasValue ? v.Value.ToString(format, CultureInfo.InvariantCulture) : "";
        }
    }

    public class ScoreSummaryRow
    {
        public int StudentID { get; set; }
        public string? StudentCode { get; set; }
        public string? FullName { get; set; }
        public Dictionary<int, decimal?> SubjectAvg { get; set; } = new();
        public decimal? Overall { get; set; }
        public string Rank => ScoreHelper.Classify(Overall);
    }

    public class ScoreSummaryViewModel
    {
        public int ClassId { get; set; }
        public int SemesterId { get; set; }
        public List<tblSubject> Subjects { get; set; } = new();
        public List<ScoreSummaryRow> Rows { get; set; } = new();
    }
}