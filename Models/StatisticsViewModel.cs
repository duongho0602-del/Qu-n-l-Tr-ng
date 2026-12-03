using System;
using System.Collections.Generic;

namespace aznews.Models
{
    public class StatisticsViewModel
    {
        // Con người
        public int Students { get; set; }
        public int Teachers { get; set; }

        // Học vụ
        public int Classes { get; set; }
        public int Subjects { get; set; }
        public int Semesters { get; set; }
        public int Scores { get; set; }
        public int AttendanceRecords { get; set; }

        // Tài khoản đăng nhập
        public int AdminAccounts { get; set; }
        public int StudentAccounts { get; set; }
        public int TeacherAccounts { get; set; }

        // Thông báo
        public int Notifications { get; set; }
        public List<RecentNotificationItem> RecentNotifications { get; set; } = new();

        // Các bảng không đọc được (sai tên bảng, thiếu quyền...)
        public List<string> Errors { get; set; } = new();

        public DateTime GeneratedAt { get; set; } = DateTime.Now;
    }

    public class RecentNotificationItem
    {
        public string Title { get; set; } = "";
        public DateTime CreatedDate { get; set; }
    }
}