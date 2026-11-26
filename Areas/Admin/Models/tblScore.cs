using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblScore")]
    public class tblScore
    {
        [Key]
        public long ScoreID { get; set; }

        public int StudentID { get; set; }
        public int SubjectID { get; set; }
        public int SemesterID { get; set; }
        public int ScoreTypeID { get; set; }

        [Range(0, 10, ErrorMessage = "Điểm phải từ 0 đến 10")]
        [Column(TypeName = "decimal(4,2)")]
        public decimal ScoreValue { get; set; }

        public int? TeacherID { get; set; }

        [StringLength(255, ErrorMessage = "Ghi chú tối đa 255 ký tự")]
        public string? Note { get; set; }

        public DateTime? UpdatedDate { get; set; }

        [ForeignKey("StudentID")]
        public tblStudent? Student { get; set; }

        [ForeignKey("SubjectID")]
        public tblSubject? Subject { get; set; }

        [ForeignKey("SemesterID")]
        public tblSemester? Semester { get; set; }

        [ForeignKey("ScoreTypeID")]
        public tblScoreType? ScoreType { get; set; }
    }
}