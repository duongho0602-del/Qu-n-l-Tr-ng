using System;
using System.Collections.Generic;

namespace aznews.Models
{
    public class ThongKeViewModel
    {
        public class SemesterItem
        {
            public int SemesterID { get; set; }
            public string SchoolYear { get; set; } = string.Empty;
            public string SemesterName { get; set; } = string.Empty;
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public bool IsCurrent { get; set; }
        }

        public class LabelCount
        {
            public string Label { get; set; } = string.Empty;
            public int Count { get; set; }
        }

        public class SubjectRow
        {
            public int SubjectID { get; set; }
            public string SubjectName { get; set; } = string.Empty;
            public decimal? AvgScore { get; set; }
            public int StudentCount { get; set; }
        }

        public class SemesterSummary
        {
            public SemesterItem Semester { get; set; } = new();
            public int Students { get; set; }
            public decimal? AvgScore { get; set; }
        }

        public class ClassRow
        {
            public string SchoolName { get; set; } = string.Empty;
            public string GradeName { get; set; } = string.Empty;
            public string ClassName { get; set; } = string.Empty;
            public int StudentCount { get; set; }
            public int MaleCount { get; set; }
            public int FemaleCount { get; set; }
        }

        // ----- Bộ lọc -----
        public List<string> SchoolYears { get; set; } = new();
        public string SchoolYear { get; set; } = string.Empty;
        public List<SemesterItem> YearSemesters { get; set; } = new();   // các học kỳ của năm học đang chọn
        public int SemesterID { get; set; }                               // 0 = cả năm học
        public string SemesterName { get; set; } = "Cả năm học";
        public string PeriodText { get; set; } = string.Empty;

        // ----- Số liệu thẻ -----
        public int StudentsWithScore { get; set; }
        public decimal? AvgScore { get; set; }
        public int ScoreEntries { get; set; }
        public int ClassCount { get; set; }

        // ----- Biểu đồ / bảng -----
        public List<LabelCount> Classifications { get; set; } = new();
        public List<LabelCount> ScoreBands { get; set; } = new();
        public List<SubjectRow> Subjects { get; set; } = new();
        public List<SemesterSummary> SemesterCompare { get; set; } = new();
        public List<ClassRow> Classes { get; set; } = new();
    }
}