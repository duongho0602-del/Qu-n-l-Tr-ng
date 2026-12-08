namespace aznews.Models
{
    public class ApprovalRow
    {
        public int RegistrationID { get; set; }
        public int TeacherUserID { get; set; }
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Specialization { get; set; } = "";
        public string TeacherCode { get; set; } = "";
        public bool HasLinkedProfile { get; set; }
        public string Status { get; set; } = RegStatus.Pending;
        public string SubmittedText { get; set; } = "";
    }

    public class ApprovalIndexViewModel
    {
        public string Status { get; set; } = "pending";   // pending | approved | rejected | all
        public int PendingCount { get; set; }
        public int ApprovedCount { get; set; }
        public int RejectedCount { get; set; }
        public List<ApprovalRow> Rows { get; set; } = new();
    }

    public class ApprovalDetailViewModel
    {
        public TeacherRegistration Reg { get; set; } = new();
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public bool AccountExists { get; set; } = true;
        public bool AccountActive { get; set; }

        public tblTeacher? Profile { get; set; }          // hồ sơ giáo viên được liên kết (nếu có)
        public bool? NameMatches { get; set; }            // họ tên khai báo có khớp hồ sơ không
        public string ConflictMessage { get; set; } = ""; // hồ sơ đã gắn với tài khoản khác...
        public string SuggestedCode { get; set; } = "";   // mã đề xuất khi phải tạo hồ sơ mới
    }
}
