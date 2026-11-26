namespace aznews.Models
{
    // 1 dòng = 1 môn học của học sinh trong 1 học kỳ
    public class StudentScoreSubjectRow
    {
        public string? SubjectName { get; set; }
        // key = ScoreTypeID, value = danh sách điểm của loại đó (có thể có nhiều điểm 15 phút...)
        public Dictionary<int, List<decimal>> ByType { get; set; } = new();
        public decimal? Avg { get; set; }
    }

    public class StudentScoreViewModel
    {
        public bool HasProfile { get; set; }
        public string? StudentCode { get; set; }
        public string? FullName { get; set; }
        public string? ClassName { get; set; }
        public int SemesterId { get; set; }
        public List<tblScoreType> Types { get; set; } = new();
        public List<StudentScoreSubjectRow> Rows { get; set; } = new();
        public decimal? Overall { get; set; }
        public string Rank => ScoreHelper.Classify(Overall);
    }
}
