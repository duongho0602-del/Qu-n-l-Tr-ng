using Microsoft.AspNetCore.Mvc.Rendering;

namespace aznews.Models
{
    public class StuApprovalRow
    {
        public int RegistrationID { get; set; }
        public int StudentUserID { get; set; }
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Phone { get; set; } = "";
        public string ClassName { get; set; } = "";
        public string StudentCode { get; set; } = "";
        public bool HasLinkedProfile { get; set; }
        public string Status { get; set; } = RegStatus.Pending;
        public string SubmittedText { get; set; } = "";
    }

    public class StuApprovalIndexViewModel
    {
        public string Status { get; set; } = "pending";   // pending | approved | rejected | all
        public int PendingCount { get; set; }
        public int ApprovedCount { get; set; }
        public int RejectedCount { get; set; }
        public List<StuApprovalRow> Rows { get; set; } = new();
    }

    public class StuApprovalDetailViewModel
    {
        public StudentRegistration Reg { get; set; } = new();
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public bool AccountExists { get; set; } = true;
        public bool AccountActive { get; set; }

        public tblStudent? Profile { get; set; }          // hồ sơ học sinh được liên kết (nếu có)
        public bool? NameMatches { get; set; }            // họ tên khai báo có khớp hồ sơ không
        public string ConflictMessage { get; set; } = ""; // hồ sơ đã gắn với tài khoản khác...
        public string SuggestedCode { get; set; } = "";   // mã đề xuất khi phải tạo hồ sơ mới
        public string RegClassName { get; set; } = "";    // lớp học sinh tự chọn
        public string ProfileClassName { get; set; } = "";// lớp trong hồ sơ có sẵn
        public int? SelectedClassId { get; set; }         // lớp mặc định chọn khi duyệt
        public List<SelectListItem> Classes { get; set; } = new();
    }
}
